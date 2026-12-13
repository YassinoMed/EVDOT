namespace MediaLib.Api.Features.Assistant;

using System.Security.Claims;
using MediaLib.Api.Infrastructure;
using MediaLib.Application.Services;
using MediaLib.Domain;
using MediaLib.Shared.Constants;
using MediaLib.Shared.Dto;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

public static class AssistantEndpoints
{
    public static IEndpointRouteBuilder MapAssistantEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var groupe = app.MapGroup("/api/assistant")
            .WithTags("Assistant");

        groupe.MapPost("/messages", async (
                AssistantQuestion question,
                IAssistantService service,
                ClaimsPrincipal principal,
                HttpContext context,
                CancellationToken ct) =>
            {
                var utilisateurId = principal.UtilisateurId();
                if (string.IsNullOrWhiteSpace(utilisateurId))
                {
                    return ErreurMetier.NonAuthentifie.Problem(context);
                }

                var adresseIp = context.Connection.RemoteIpAddress?.ToString();
                var resultat = await service
                    .DemanderAsync(utilisateurId, principal.IsInRole(Roles.Admin), adresseIp, question, ct)
                    .ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.Ok(resultat.Valeur)
                    : resultat.Erreur!.Problem(context);
            })
            .RequireRateLimiting("assistant")
            .WithName("PoserQuestionAssistant")
            .WithSummary("Poser une question à l'assistant (RAG hybride Gemini + NVIDIA)")
            .Produces<AssistantReponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        groupe.MapGet("/conversations", async (
                IAssistantService service,
                ClaimsPrincipal principal,
                HttpContext context,
                int page,
                int taille,
                CancellationToken ct) =>
            {
                var utilisateurId = principal.UtilisateurId();
                if (string.IsNullOrWhiteSpace(utilisateurId))
                {
                    return ErreurMetier.NonAuthentifie.Problem(context);
                }

                var resultat = await service
                    .MesConversationsAsync(utilisateurId, page < 1 ? 1 : page, taille is < 1 or > 100 ? 20 : taille, ct)
                    .ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.Ok(resultat.Valeur)
                    : resultat.Erreur!.Problem(context);
            })
            .WithName("ListerConversationsAssistant")
            .WithSummary("Conversations de l'utilisateur connecté")
            .Produces<PagedResult<AssistantConversationResume>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        groupe.MapGet("/conversations/{id:guid}", async (
                Guid id,
                IAssistantService service,
                ClaimsPrincipal principal,
                HttpContext context,
                CancellationToken ct) =>
            {
                var utilisateurId = principal.UtilisateurId();
                if (string.IsNullOrWhiteSpace(utilisateurId))
                {
                    return ErreurMetier.NonAuthentifie.Problem(context);
                }

                var resultat = await service
                    .ObtenirConversationAsync(utilisateurId, id, ct)
                    .ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.Ok(resultat.Valeur)
                    : resultat.Erreur!.Problem(context);
            })
            .WithName("ObtenirConversationAssistant")
            .WithSummary("Détail d'une conversation (propriétaire uniquement)")
            .Produces<AssistantConversationDetail>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        groupe.MapDelete("/conversations/{id:guid}", async (
                Guid id,
                IAssistantService service,
                ClaimsPrincipal principal,
                HttpContext context,
                CancellationToken ct) =>
            {
                var utilisateurId = principal.UtilisateurId();
                if (string.IsNullOrWhiteSpace(utilisateurId))
                {
                    return ErreurMetier.NonAuthentifie.Problem(context);
                }

                var resultat = await service
                    .SupprimerConversationAsync(utilisateurId, id, ct)
                    .ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.NoContent()
                    : resultat.Erreur!.Problem(context);
            })
            .WithName("SupprimerConversationAssistant")
            .WithSummary("Supprimer sa propre conversation")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        groupe.MapPost("/messages/{id:guid}/signaler", async (
                Guid id,
                SignalementAssistantRequest demande,
                IAssistantService service,
                ClaimsPrincipal principal,
                HttpContext context,
                CancellationToken ct) =>
            {
                var utilisateurId = principal.UtilisateurId();
                if (string.IsNullOrWhiteSpace(utilisateurId))
                {
                    return ErreurMetier.NonAuthentifie.Problem(context);
                }

                var resultat = await service
                    .SignalerAsync(utilisateurId, id, demande, ct)
                    .ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.NoContent()
                    : resultat.Erreur!.Problem(context);
            })
            .RequireRateLimiting("assistant")
            .WithName("SignalerMessageAssistant")
            .WithSummary("Signaler une réponse de l'assistant (métadonnées uniquement)")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return groupe;
    }
}
