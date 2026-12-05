namespace MediaLib.Api.Features.Avis;

using System.Security.Claims;
using MediaLib.Api.Infrastructure;
using MediaLib.Application.Services;
using MediaLib.Domain;
using MediaLib.Shared.Constants;
using MediaLib.Shared.Dto;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

public static class AvisEndpoints
{
    public static IEndpointRouteBuilder MapAvisEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var groupe = app.MapGroup("/api/livres/{livreId:int}/avis").WithTags("Avis");

        groupe.MapGet("", async (
                int livreId,
                IAvisService service,
                CancellationToken ct) =>
                TypedResults.Ok(
                    await service.ParLivreAsync(livreId, ct).ConfigureAwait(false)))
            .AllowAnonymous()
            .WithName("AvisDuLivre")
            .WithSummary("Avis approuvés d'un livre")
            .Produces<List<AvisDto>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest);

        groupe.MapPost("", async (
                int livreId,
                AvisCreer demande,
                IAvisService service,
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
                    .PublierAsync(livreId, utilisateurId, demande, ct)
                    .ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.Created($"/api/livres/{livreId}/avis", resultat.Valeur)
                    : resultat.Erreur!.Problem(context);
            })
            .RequireAuthorization(Politiques.PeutEmprunter)
            .WithName("PublierAvis")
            .WithSummary("Déposer un avis (réservé aux membres ayant emprunté le livre)")
            .Produces<AvisDto>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        var moderation = app.MapGroup("/api/avis").WithTags("Avis");

        moderation.MapGet("", async (
                string? statut,
                int page,
                int taille,
                IAvisService service,
                CancellationToken ct) =>
            {
                var (items, total) = await service
                    .RechercherAsync(statut, page <= 0 ? 1 : page, taille <= 0 ? 20 : taille, ct)
                    .ConfigureAwait(false);
                return TypedResults.Ok(new PagedResult<AvisDto>(items, page, taille, total));
            })
            .RequireAuthorization(Politiques.PeutGererCatalogue)
            .WithName("ModererAvis")
            .WithSummary("File de modération des avis (Bibliothecaire ou Admin)")
            .Produces<PagedResult<AvisDto>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        moderation.MapPost("/{id:int}/approuver", async (
                int id,
                IAvisService service,
                ClaimsPrincipal principal,
                HttpContext context,
                CancellationToken ct) =>
            {
                var moderateurId = principal.UtilisateurId();
                if (string.IsNullOrWhiteSpace(moderateurId))
                {
                    return ErreurMetier.NonAuthentifie.Problem(context);
                }

                var resultat = await service.ApprouverAsync(id, moderateurId, ct).ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.NoContent()
                    : resultat.Erreur!.Problem(context);
            })
            .RequireAuthorization(Politiques.PeutGererCatalogue)
            .WithName("ApprouverAvis")
            .WithSummary("Approuver un avis en attente")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        moderation.MapPost("/{id:int}/refuser", async (
                int id,
                IAvisService service,
                ClaimsPrincipal principal,
                HttpContext context,
                CancellationToken ct) =>
            {
                var moderateurId = principal.UtilisateurId();
                if (string.IsNullOrWhiteSpace(moderateurId))
                {
                    return ErreurMetier.NonAuthentifie.Problem(context);
                }

                var resultat = await service.RefuserAsync(id, moderateurId, ct).ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.NoContent()
                    : resultat.Erreur!.Problem(context);
            })
            .RequireAuthorization(Politiques.PeutGererCatalogue)
            .WithName("RefuserAvis")
            .WithSummary("Refuser un avis en attente")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }
}
