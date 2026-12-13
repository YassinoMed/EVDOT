namespace MediaLib.Api.Features.Recommendations;

using System.Security.Claims;
using MediaLib.Api.Infrastructure;
using MediaLib.Application.Recommendations;
using MediaLib.Domain;
using MediaLib.Shared.Constants;
using MediaLib.Shared.Dto;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

/// <summary>Endpoints du moteur de recommandation hybride (ADR 0018, MediaLib 3.0).</summary>
public static class RecommandationsEndpoints
{
    public static IEndpointRouteBuilder MapRecommandationsEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var groupe = app.MapGroup("/api/recommandations").WithTags("Recommandations");

        // Recommandations personnalisées : réservées au membre authentifié.
        groupe.MapGet("/moi", async (
                ClaimsPrincipal principal,
                IRecommandationAvanceeService service,
                HttpContext context,
                CancellationToken ct) =>
            {
                var utilisateurId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrWhiteSpace(utilisateurId))
                {
                    return ErreurMetier.NonAuthentifie.Problem(context);
                }

                var resultat = await service.PourMoiAsync(utilisateurId, null, ct).ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.Ok(resultat.Valeur)
                    : resultat.Erreur!.Problem(context);
            })
            .RequireAuthorization(Politiques.PeutEmprunter)
            .WithName("MesRecommandations")
            .WithSummary("Recommandations hybrides personnalisées et expliquées")
            .Produces<RecommandationsResultat>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        // Livres similaires : information publique, cohérente avec la lecture libre du catalogue.
        groupe.MapGet("/similaires/{livreId:int}", async (
                int livreId,
                IRecommandationAvanceeService service,
                HttpContext context,
                CancellationToken ct) =>
            {
                var resultat = await service.SimilairesAsync(livreId, null, ct).ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.Ok(resultat.Valeur)
                    : resultat.Erreur!.Problem(context);
            })
            .AllowAnonymous()
            .WithName("LivresSimilaires")
            .WithSummary("Livres semblables à un livre donné (contenu + sémantique)")
            .Produces<RecommandationsResultat>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        // Tendance : les livres les plus empruntés du fonds (sert aussi le cold-start).
        groupe.MapGet("/tendance", async (
                IRecommandationAvanceeService service,
                CancellationToken ct) =>
            {
                var resultat = await service.TendanceAsync(null, ct).ConfigureAwait(false);
                return TypedResults.Ok(resultat.Valeur);
            })
            .AllowAnonymous()
            .WithName("TendanceCatalogue")
            .WithSummary("Livres les plus empruntés du fonds (disponibles)")
            .Produces<RecommandationsResultat>(StatusCodes.Status200OK);

        // Feedback utilisateur : tracé au journal d'audit (v1, ADR 0018 §6).
        groupe.MapPost("/feedback/{livreId:int}", async (
                int livreId,
                FeedbackRecommandation demande,
                ClaimsPrincipal principal,
                IRecommandationAvanceeService service,
                HttpContext context,
                CancellationToken ct) =>
            {
                var utilisateurId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrWhiteSpace(utilisateurId))
                {
                    return ErreurMetier.NonAuthentifie.Problem(context);
                }

                var resultat = await service
                    .EnregistrerFeedbackAsync(utilisateurId, livreId, demande.Type, ct)
                    .ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.NoContent()
                    : resultat.Erreur!.Problem(context);
            })
            .RequireAuthorization(Politiques.PeutEmprunter)
            .WithName("FeedbackRecommandation")
            .WithSummary("Signaler un retour sur une recommandation (interesse | pas-interesse | deja-lu | sans-interet)")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }
}

/// <summary>Corps du feedback de recommandation.</summary>
public sealed record FeedbackRecommandation(string Type);
