namespace MediaLib.Api.Features.Admin;

using MediaLib.Api.Infrastructure;
using MediaLib.Application.Services;
using MediaLib.Domain;
using MediaLib.Shared.Constants;
using MediaLib.Shared.Dto;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

public static class AdminEtMaintenanceEndpoints
{
    public static IEndpointRouteBuilder MapMaintenanceEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var groupe = app.MapGroup("/api/admin/maintenance")
            .WithTags("Administration")
            .RequireAuthorization(Politiques.EstAdmin);

        groupe.MapPost("/sauvegarde", async (
                ISauvegardeService service,
                HttpContext context,
                CancellationToken ct) =>
            {
                var resultat = await service.CreerAsync(ct).ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.Ok(resultat.Valeur!)
                    : resultat.Erreur!.Problem(context);
            })
            .WithName("CreerSauvegarde")
            .WithSummary("Déclencher une sauvegarde de la base (Admin)")
            .Produces<SauvegardeDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict);

        groupe.MapGet("/sauvegardes", async (
                ISauvegardeService service,
                CancellationToken ct) =>
                TypedResults.Ok(await service.ListerAsync(ct).ConfigureAwait(false)))
            .WithName("ListerSauvegardes")
            .WithSummary("Liste des sauvegardes disponibles (Admin)")
            .Produces<List<SauvegardeDto>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        return app;
    }
}
