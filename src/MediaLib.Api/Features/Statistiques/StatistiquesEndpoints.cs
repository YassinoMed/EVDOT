namespace MediaLib.Api.Features.Statistiques;

using System.Security.Claims;
using MediaLib.Api.Infrastructure;
using MediaLib.Application.Services;
using MediaLib.Domain;
using MediaLib.Shared.Constants;
using MediaLib.Shared.Dto;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

public static class StatistiquesEndpoints
{
    public static IEndpointRouteBuilder MapStatistiquesEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var groupe = app.MapGroup("/api/statistiques").WithTags("Statistiques");

        groupe.MapGet("/moi", async (
                IStatistiquesService service,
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
                    await service.StatistiquesMembreAsync(utilisateurId, ct).ConfigureAwait(false));
            })
            .RequireAuthorization(Politiques.PeutEmprunter)
            .WithName("MesStatistiques")
            .WithSummary("Statistiques de lecture du membre")
            .Produces<StatistiquesMembreDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        groupe.MapGet("/tableau-de-bord", async (
                IStatistiquesService service,
                CancellationToken ct) =>
                TypedResults.Ok(await service.TableauBordAsync(ct).ConfigureAwait(false)))
            .RequireAuthorization(Politiques.PeutGererCatalogue)
            .WithName("TableauDeBord")
            .WithSummary("Indicateurs clés de la médiathèque (Bibliothecaire ou Admin)")
            .Produces<TableauBordDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        return app;
    }
}
