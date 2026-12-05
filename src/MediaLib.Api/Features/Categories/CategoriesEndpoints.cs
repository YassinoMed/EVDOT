namespace MediaLib.Api.Features.Categories;

using MediaLib.Api.Infrastructure;
using MediaLib.Application.Services;
using MediaLib.Shared.Constants;
using MediaLib.Shared.Dto;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

public static class CategoriesEndpoints
{
    public static IEndpointRouteBuilder MapCategoriesEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var groupe = app.MapGroup("/api/categories").WithTags("Categories");

        groupe.MapGet("", async (ICategorieService service, CancellationToken ct) =>
                TypedResults.Ok(await service.ListerAsync(ct).ConfigureAwait(false)))
            .AllowAnonymous()
            .WithName("ListerCategories")
            .WithSummary("Liste des catégories")
            .Produces<List<CategorieDto>>(StatusCodes.Status200OK);

        groupe.MapGet("/{id:int}", async (
                int id,
                ICategorieService service,
                HttpContext context,
                CancellationToken ct) =>
            {
                var resultat = await service.ObtenirAsync(id, ct).ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.Ok(resultat.Valeur!)
                    : resultat.Erreur!.Problem(context);
            })
            .AllowAnonymous()
            .WithName("ObtenirCategorie")
            .WithSummary("Détail d'une catégorie")
            .Produces<CategorieDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        groupe.MapPost("", async (
                CategorieCreer demande,
                ICategorieService service,
                HttpContext context,
                CancellationToken ct) =>
            {
                var resultat = await service.CreerAsync(demande, ct).ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.Created($"/api/categories/{resultat.Valeur!.Id}", resultat.Valeur)
                    : resultat.Erreur!.Problem(context);
            })
            .RequireAuthorization(Politiques.PeutGererCatalogue)
            .WithName("CreerCategorie")
            .WithSummary("Créer une catégorie (Bibliothecaire ou Admin)")
            .Produces<CategorieDto>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict);

        groupe.MapPut("/{id:int}", async (
                int id,
                CategorieCreer demande,
                ICategorieService service,
                HttpContext context,
                CancellationToken ct) =>
            {
                var resultat = await service.ModifierAsync(id, demande, ct).ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.NoContent()
                    : resultat.Erreur!.Problem(context);
            })
            .RequireAuthorization(Politiques.PeutGererCatalogue)
            .WithName("ModifierCategorie")
            .WithSummary("Remplacer une catégorie (Bibliothecaire ou Admin)")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        groupe.MapDelete("/{id:int}", async (
                int id,
                ICategorieService service,
                HttpContext context,
                CancellationToken ct) =>
            {
                var resultat = await service.SupprimerAsync(id, ct).ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.NoContent()
                    : resultat.Erreur!.Problem(context);
            })
            .RequireAuthorization(Politiques.PeutGererCatalogue)
            .WithName("SupprimerCategorie")
            .WithSummary("Supprimer une catégorie non liée (Bibliothecaire ou Admin)")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }
}
