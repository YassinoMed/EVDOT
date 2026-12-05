namespace MediaLib.Api.Features.Exemplaires;

using MediaLib.Api.Infrastructure;
using MediaLib.Application.Services;
using MediaLib.Domain;
using MediaLib.Shared.Constants;
using MediaLib.Shared.Dto;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

public static class ExemplairesEndpoints
{
    public static IEndpointRouteBuilder MapExemplairesEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var groupe = app.MapGroup("/api/livres/{livreId:int}/exemplaires")
            .WithTags("Exemplaires")
            .RequireAuthorization(Politiques.PeutGererCatalogue);

        groupe.MapGet("", async (
                int livreId,
                IExemplaireService service,
                HttpContext context,
                CancellationToken ct) =>
            {
                var resultat = await service.ParLivreAsync(livreId, ct).ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.Ok(resultat.Valeur!)
                    : resultat.Erreur!.Problem(context);
            })
            .WithName("InventaireLivre")
            .WithSummary("Inventaire physique d'un livre (Bibliothecaire ou Admin)")
            .Produces<List<ExemplaireDto>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        groupe.MapPost("", async (
                int livreId,
                ExemplaireCreer demande,
                IExemplaireService service,
                HttpContext context,
                CancellationToken ct) =>
            {
                var resultat = await service
                    .CreerAsync(livreId, demande, ct)
                    .ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.Created(
                        $"/api/livres/{livreId}/exemplaires/{resultat.Valeur!.Id}",
                        resultat.Valeur)
                    : resultat.Erreur!.Problem(context);
            })
            .WithName("CreerExemplaire")
            .WithSummary("Ajouter un exemplaire physique (met à jour le stock)")
            .Produces<ExemplaireDto>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        groupe.MapPut("/{id:int}", async (
                int livreId,
                int id,
                ExemplaireModifier demande,
                IExemplaireService service,
                HttpContext context,
                CancellationToken ct) =>
            {
                var resultat = await service
                    .ModifierAsync(livreId, id, demande, ct)
                    .ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.Ok(resultat.Valeur!)
                    : resultat.Erreur!.Problem(context);
            })
            .WithName("ModifierExemplaire")
            .WithSummary("Déplacer ou changer l'état d'un exemplaire")
            .Produces<ExemplaireDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        groupe.MapDelete("/{id:int}", async (
                int livreId,
                int id,
                IExemplaireService service,
                HttpContext context,
                CancellationToken ct) =>
            {
                var resultat = await service.SupprimerAsync(livreId, id, ct).ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.NoContent()
                    : resultat.Erreur!.Problem(context);
            })
            .WithName("SupprimerExemplaire")
            .WithSummary("Retirer un exemplaire non emprunté")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }
}
