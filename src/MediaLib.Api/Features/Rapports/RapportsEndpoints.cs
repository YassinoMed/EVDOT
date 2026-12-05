namespace MediaLib.Api.Features.Rapports;

using MediaLib.Application.Services;
using MediaLib.Shared.Constants;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

public static class RapportsEndpoints
{
    public static IEndpointRouteBuilder MapRapportsEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var groupe = app.MapGroup("/api/rapports")
            .WithTags("Rapports")
            .RequireAuthorization(Politiques.PeutGererCatalogue);

        groupe.MapGet("/emprunts.pdf", async (
                bool? enRetard,
                IRapportService service,
                CancellationToken ct) =>
            {
                var contenu = await service
                    .EmpruntsPdfAsync(enRetard == true, ct)
                    .ConfigureAwait(false);
                return TypedResults.File(contenu, "application/pdf", "rapport-emprunts.pdf");
            })
            .WithName("RapportEmpruntsPdf")
            .WithSummary("Rapport PDF des emprunts (Bibliothecaire ou Admin)")
            .Produces(StatusCodes.Status200OK, contentType: "application/pdf")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        groupe.MapGet("/amendes.pdf", async (
                IRapportService service,
                CancellationToken ct) =>
            {
                var contenu = await service.AmendesPdfAsync(ct).ConfigureAwait(false);
                return TypedResults.File(contenu, "application/pdf", "rapport-amendes.pdf");
            })
            .WithName("RapportAmendesPdf")
            .WithSummary("Rapport PDF des amendes (Bibliothecaire ou Admin)")
            .Produces(StatusCodes.Status200OK, contentType: "application/pdf")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        return app;
    }
}
