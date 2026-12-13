namespace MediaLib.Api.Features.Admin;

using System.Security.Claims;
using MediaLib.Api.Infrastructure;
using MediaLib.Application.Ports;
using MediaLib.Application.Services;
using MediaLib.Domain;
using MediaLib.Shared.Constants;
using MediaLib.Shared.Dto;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

public static class AdminAssistantEndpoints
{
    public static IEndpointRouteBuilder MapAdminAssistantEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var groupe = app.MapGroup("/api/admin/assistant")
            .WithTags("Administration")
            .RequireAuthorization(Politiques.EstAdmin);

        groupe.MapGet("/statistiques", async (
                IAdminAssistantService service,
                CancellationToken ct) =>
                TypedResults.Ok(await service.StatistiquesAsync(ct).ConfigureAwait(false)))
            .WithName("StatistiquesAssistant")
            .WithSummary("Indicateurs agrégés de l'assistant (Admin)")
            .Produces<AssistantAdminStats>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        groupe.MapGet("/signalements", async (
                IAdminAssistantService service,
                string? statut,
                int page,
                int taille,
                HttpContext context,
                CancellationToken ct) =>
            {
                var resultat = await service
                    .SignalementsAsync(statut, page < 1 ? 1 : page, taille is < 1 or > 100 ? 20 : taille, ct)
                    .ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.Ok(resultat.Valeur)
                    : resultat.Erreur!.Problem(context);
            })
            .WithName("ListerSignalementsAssistant")
            .WithSummary("Signalements de l'assistant, sans contenu de conversation (Admin)")
            .Produces<PagedResult<AssistantSignalementDto>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        groupe.MapPost("/signalements/{id:guid}/traiter", async (
                Guid id,
                TraiterSignalementRequest demande,
                IAdminAssistantService service,
                ClaimsPrincipal principal,
                HttpContext context,
                CancellationToken ct) =>
            {
                var adminId = principal.UtilisateurId();
                if (string.IsNullOrWhiteSpace(adminId))
                {
                    return ErreurMetier.NonAuthentifie.Problem(context);
                }

                var resultat = await service
                    .TraiterSignalementAsync(adminId, id, demande, ct)
                    .ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.NoContent()
                    : resultat.Erreur!.Problem(context);
            })
            .WithName("TraiterSignalementAssistant")
            .WithSummary("Traiter ou rejeter un signalement (Admin)")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        groupe.MapPost("/reindex", async (
                IAdminAssistantService service,
                CancellationToken ct) =>
            {
                var resultat = await service.ReindexerAsync(ct).ConfigureAwait(false);
                return TypedResults.Ok(new AssistantReindexResultatDto(
                    resultat.Valeur!.Documents,
                    resultat.Valeur.ChunksMisAJour,
                    resultat.Valeur.ChunksSupprimes,
                    resultat.Valeur.Duree.TotalSeconds,
                    DateTimeOffset.UtcNow));
            })
            .RequireRateLimiting("assistant-admin")
            .WithName("ReindexerAssistant")
            .WithSummary("Réindexer le catalogue pour l'assistant (Admin)")
            .Produces<AssistantReindexResultatDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        return groupe;
    }
}
