namespace MediaLib.Api.Features.JournalAudit;

using MediaLib.Api.Infrastructure;
using MediaLib.Application.Services;
using MediaLib.Shared.Constants;
using MediaLib.Shared.Dto;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

public static class JournalAuditEndpoints
{
    public static IEndpointRouteBuilder MapJournalAuditEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var groupe = app.MapGroup("/api/journal-audit").WithTags("Journal d'audit");

        // GET /api/journal-audit — rechercher des entrées d'audit (personnel)
        groupe.MapGet("", async (
            string? action,
            string? utilisateurId,
            DateTimeOffset? du,
            DateTimeOffset? au,
            int page,
            int taille,
            IJournalAuditService service,
            HttpContext context,
            CancellationToken ct) =>
        {
            var filtre = new JournalAuditFiltre(
                Action: action,
                UtilisateurId: utilisateurId,
                Du: du,
                Au: au,
                Page: page <= 0 ? 1 : page,
                Taille: taille <= 0 ? 50 : taille);

            var resultat = await service.RechercherAsync(filtre, ct).ConfigureAwait(false);
            return resultat.EstSucces
                ? TypedResults.Ok(resultat.Valeur!)
                : resultat.Erreur!.Problem(context);
        })
        .RequireAuthorization(Politiques.PeutGererCatalogue)
        .WithName("RechercherJournalAudit")
        .WithSummary("Rechercher des entrées du journal d'audit (Bibliothecaire ou Admin)")
        .Produces<PagedResult<JournalAuditDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden);

        return app;
    }
}
