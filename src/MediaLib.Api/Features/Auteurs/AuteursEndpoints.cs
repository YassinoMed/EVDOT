namespace MediaLib.Api.Features.Auteurs;

using MediaLib.Api.Infrastructure;
using MediaLib.Application.Services;
using MediaLib.Shared.Constants;
using MediaLib.Shared.Dto;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

public static class AuteursEndpoints
{
    public static IEndpointRouteBuilder MapAuteursEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var groupe = app.MapGroup("/api/auteurs").WithTags("Auteurs");

        groupe.MapGet("", async (IAuteurService service, CancellationToken ct) =>
                TypedResults.Ok(await service.ListerAsync(ct).ConfigureAwait(false)))
            .AllowAnonymous()
            .WithName("ListerAuteurs")
            .WithSummary("Liste des auteurs")
            .Produces<List<AuteurDto>>(StatusCodes.Status200OK);

        groupe.MapGet("/{id:int}", async (
                int id,
                IAuteurService service,
                HttpContext context,
                CancellationToken ct) =>
            {
                var resultat = await service.ObtenirAsync(id, ct).ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.Ok(resultat.Valeur!)
                    : resultat.Erreur!.Problem(context);
            })
            .AllowAnonymous()
            .WithName("ObtenirAuteur")
            .WithSummary("Détail d'un auteur")
            .Produces<AuteurDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        groupe.MapPost("", async (
                AuteurCreer demande,
                IAuteurService service,
                HttpContext context,
                CancellationToken ct) =>
            {
                var resultat = await service.CreerAsync(demande, ct).ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.Created($"/api/auteurs/{resultat.Valeur!.Id}", resultat.Valeur)
                    : resultat.Erreur!.Problem(context);
            })
            .RequireAuthorization(Politiques.PeutGererCatalogue)
            .WithName("CreerAuteur")
            .WithSummary("Créer un auteur (Bibliothecaire ou Admin)")
            .Produces<AuteurDto>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict);

        groupe.MapPut("/{id:int}", async (
                int id,
                AuteurCreer demande,
                IAuteurService service,
                HttpContext context,
                CancellationToken ct) =>
            {
                var resultat = await service.ModifierAsync(id, demande, ct).ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.NoContent()
                    : resultat.Erreur!.Problem(context);
            })
            .RequireAuthorization(Politiques.PeutGererCatalogue)
            .WithName("ModifierAuteur")
            .WithSummary("Remplacer un auteur (Bibliothecaire ou Admin)")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        groupe.MapDelete("/{id:int}", async (
                int id,
                IAuteurService service,
                HttpContext context,
                CancellationToken ct) =>
            {
                var resultat = await service.SupprimerAsync(id, ct).ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.NoContent()
                    : resultat.Erreur!.Problem(context);
            })
            .RequireAuthorization(Politiques.PeutGererCatalogue)
            .WithName("SupprimerAuteur")
            .WithSummary("Supprimer un auteur non lié (Bibliothecaire ou Admin)")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }
}
