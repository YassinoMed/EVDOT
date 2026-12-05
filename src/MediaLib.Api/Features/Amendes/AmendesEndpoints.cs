namespace MediaLib.Api.Features.Amendes;

using System.Security.Claims;
using MediaLib.Api.Infrastructure;
using MediaLib.Application.Services;
using MediaLib.Domain;
using MediaLib.Shared.Constants;
using MediaLib.Shared.Dto;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

public static class AmendesEndpoints
{
    public static IEndpointRouteBuilder MapAmendesEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var groupe = app.MapGroup("/api/amendes").WithTags("Amendes");

        groupe.MapGet("/moi", async (
                IAmendeService service,
                ClaimsPrincipal principal,
                HttpContext context,
                CancellationToken ct) =>
            {
                var utilisateurId = principal.UtilisateurId();
                if (string.IsNullOrWhiteSpace(utilisateurId))
                {
                    return ErreurMetier.NonAuthentifie.Problem(context);
                }

                return TypedResults.Ok(
                    await service.MesAmendesAsync(utilisateurId, ct).ConfigureAwait(false));
            })
            .RequireAuthorization(Politiques.PeutEmprunter)
            .WithName("MesAmendes")
            .WithSummary("Mes amendes de retard")
            .Produces<List<AmendeDto>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        groupe.MapGet("", async (
                IAmendeService service,
                CancellationToken ct) =>
                TypedResults.Ok(await service.ListerAsync(ct).ConfigureAwait(false)))
            .RequireAuthorization(Politiques.PeutGererCatalogue)
            .WithName("ListerAmendes")
            .WithSummary("Toutes les amendes (Bibliothecaire ou Admin)")
            .Produces<List<AmendeDto>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        groupe.MapPost("/{id:int}/payer", async (
                int id,
                IAmendeService service,
                ClaimsPrincipal principal,
                HttpContext context,
                CancellationToken ct) =>
            {
                var utilisateurId = principal.UtilisateurId();
                if (string.IsNullOrWhiteSpace(utilisateurId))
                {
                    return ErreurMetier.NonAuthentifie.Problem(context);
                }

                var resultat = await service.PayerAsync(id, utilisateurId, ct).ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.NoContent()
                    : resultat.Erreur!.Problem(context);
            })
            .RequireAuthorization(Politiques.PeutEmprunter)
            .WithName("PayerAmende")
            .WithSummary("Payer une amende de retard")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        groupe.MapPost("/{id:int}/annuler", async (
                int id,
                IAmendeService service,
                HttpContext context,
                CancellationToken ct) =>
            {
                var resultat = await service.AnnulerAsync(id, ct).ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.NoContent()
                    : resultat.Erreur!.Problem(context);
            })
            .RequireAuthorization(Politiques.PeutGererCatalogue)
            .WithName("AnnulerAmende")
            .WithSummary("Annuler une amende (Bibliothecaire ou Admin)")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }
}
