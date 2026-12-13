namespace MediaLib.Api.Features.Livres;

using System.Security.Claims;
using MediaLib.Api.Infrastructure;
using MediaLib.Application.Services;
using MediaLib.Domain;
using MediaLib.Shared.Constants;
using MediaLib.Shared.Dto;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Caching.Hybrid;

public static class LivresEndpoints
{
    public static IEndpointRouteBuilder MapLivresEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var groupe = app.MapGroup("/api/livres").WithTags("Livres");

        groupe.MapGet("", async (
                [AsParameters] LivreFiltre filtre,
                ILivreService service,
                HybridCache cache,
                HttpContext context,
                CancellationToken ct) =>
            {
                // ADR 0019 : liste du catalogue mise en cache (60 s, tag invalidé sur écriture).
                // Seules les lectures en succès sont mises en cache (les erreurs ne le sont pas).
                var page = await cache.GetOrCreateAsync(
                    CacheCatalogue.Cle(filtre),
                    async (annule) =>
                    {
                        var resultat = await service.RechercherAsync(filtre, annule).ConfigureAwait(false);
                        return resultat.EstSucces ? resultat.Valeur : null;
                    },
                    CacheCatalogue.Options,
                    tags: [CacheCatalogue.Tag],
                    cancellationToken: ct).ConfigureAwait(false);
                if (page is not null)
                {
                    return TypedResults.Ok(page);
                }

                var resultat = await service.RechercherAsync(filtre, ct).ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.Ok(resultat.Valeur!)
                    : resultat.Erreur!.Problem(context);
            })
            .AllowAnonymous()
            .WithName("ListerLivres")
            .WithSummary("Liste paginée des livres (recherche, catégorie, tri et sens)")
            .Produces<PagedResult<LivreResume>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest);

        groupe.MapGet("/{id:int}", async (
                int id,
                ILivreService service,
                HttpContext context,
                CancellationToken ct) =>
            {
                var resultat = await service.ObtenirAsync(id, ct).ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.Ok(resultat.Valeur!)
                    : resultat.Erreur!.Problem(context);
            })
            .AllowAnonymous()
            .WithName("ObtenirLivre")
            .WithSummary("Détail d'un livre")
            .Produces<LivreDetail>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        groupe.MapGet("/recommandations", async (
                IRecommandationService service,
                ClaimsPrincipal principal,
                HttpContext context,
                CancellationToken ct) =>
            {
                var utilisateurId = principal.UtilisateurId();
                if (string.IsNullOrWhiteSpace(utilisateurId))
                {
                    return ErreurMetier.NonAuthentifie.Problem(context);
                }

                var recommandations = await service
                    .PourMembreAsync(utilisateurId, limite: 6, ct)
                    .ConfigureAwait(false);
                return TypedResults.Ok(recommandations);
            })
            .RequireAuthorization(Politiques.PeutEmprunter)
            .WithName("Recommandations")
            .WithSummary("Suggestions fondées sur l'historique de lecture du membre")
            .Produces<List<LivreResume>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        groupe.MapGet("/export.csv", async (
                IImportExportService service,
                CancellationToken ct) =>
            {
                var contenu = await service.ExporterCatalogueAsync(ct).ConfigureAwait(false);
                return TypedResults.File(contenu, "text/csv; charset=utf-8", "catalogue-medialib.csv");
            })
            .RequireAuthorization(Politiques.PeutGererCatalogue)
            .WithName("ExporterCatalogue")
            .WithSummary("Exporter le catalogue en CSV (Bibliothecaire ou Admin)")
            .Produces(StatusCodes.Status200OK, contentType: "text/csv")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        groupe.MapPost("/import", async (
                IFormFile fichier,
                IImportExportService service,
                HttpContext context,
                CancellationToken ct) =>
            {
                if (fichier.Length == 0)
                {
                    return ErreursMetier.FichierInvalide.Problem(context);
                }

                await using var flux = fichier.OpenReadStream();
                var resultat = await service.ImporterCatalogueAsync(flux, ct).ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.Ok(resultat.Valeur!)
                    : resultat.Erreur!.Problem(context);
            })
            .DisableAntiforgery()
            .RequireAuthorization(Politiques.PeutGererCatalogue)
            .WithName("ImporterCatalogue")
            .WithSummary("Importer un catalogue CSV (Bibliothecaire ou Admin)")
            .Produces<ImportResultatDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        groupe.MapPost("", async (
                LivreCreer demande,
                ILivreService service,
                HttpContext context,
                CancellationToken ct) =>
            {
                var resultat = await service.CreerAsync(demande, ct).ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.Created($"/api/livres/{resultat.Valeur!.Id}", resultat.Valeur)
                    : resultat.Erreur!.Problem(context);
            })
            .RequireAuthorization(Politiques.PeutGererCatalogue)
            .WithName("CreerLivre")
            .WithSummary("Créer un livre (Bibliothecaire ou Admin)")
            .Produces<LivreDetail>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        groupe.MapPut("/{id:int}", async (
                int id,
                LivreModifier demande,
                ILivreService service,
                HttpContext context,
                CancellationToken ct) =>
            {
                var resultat = await service.ModifierAsync(id, demande, ct).ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.NoContent()
                    : resultat.Erreur!.Problem(context);
            })
            .RequireAuthorization(Politiques.PeutGererCatalogue)
            .WithName("ModifierLivre")
            .WithSummary("Remplacer un livre (Bibliothecaire ou Admin)")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        groupe.MapDelete("/{id:int}", async (
                int id,
                ILivreService service,
                HttpContext context,
                CancellationToken ct) =>
            {
                var resultat = await service.SupprimerAsync(id, ct).ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.NoContent()
                    : resultat.Erreur!.Problem(context);
            })
            .RequireAuthorization(Politiques.PeutGererCatalogue)
            .WithName("SupprimerLivre")
            .WithSummary("Supprimer un livre non lié (Bibliothecaire ou Admin)")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        var couvertures = app.MapGroup("/api/livres/{id:int}/couverture").WithTags("Livres");

        couvertures.MapGet("", async (
                int id,
                ICouvertureService service,
                CancellationToken ct) =>
            {
                var couverture = await service.LireAsync(id, ct).ConfigureAwait(false);
                if (couverture is null)
                {
                    return Results.NotFound();
                }

                return Results.Stream(couverture.Value.Contenu, couverture.Value.ContentType);
            })
            .AllowAnonymous()
            .WithName("LireCouverture")
            .WithSummary("Image de couverture d'un livre")
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        couvertures.MapPost("", async (
                int id,
                IFormFile fichier,
                ICouvertureService service,
                HttpContext context,
                CancellationToken ct) =>
            {
                if (fichier.Length == 0)
                {
                    return ErreursMetier.FichierInvalide.Problem(context);
                }

                await using var flux = fichier.OpenReadStream();
                var resultat = await service
                    .TeleverserAsync(id, flux, fichier.ContentType, fichier.Length, ct)
                    .ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.Ok(new { url = resultat.Valeur })
                    : resultat.Erreur!.Problem(context);
            })
            .DisableAntiforgery()
            .RequireAuthorization(Politiques.PeutGererCatalogue)
            .WithName("TeleverserCouverture")
            .WithSummary("Téléverser une couverture JPEG/PNG/WebP (2 Mo max)")
            .Produces(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        couvertures.MapDelete("", async (
                int id,
                ICouvertureService service,
                HttpContext context,
                CancellationToken ct) =>
            {
                var resultat = await service.SupprimerAsync(id, ct).ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.NoContent()
                    : resultat.Erreur!.Problem(context);
            })
            .RequireAuthorization(Politiques.PeutGererCatalogue)
            .WithName("SupprimerCouverture")
            .WithSummary("Supprimer la couverture d'un livre")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }
}
