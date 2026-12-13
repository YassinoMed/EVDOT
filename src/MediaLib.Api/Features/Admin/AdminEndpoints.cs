namespace MediaLib.Api.Features.Admin;

using MediaLib.Api.Infrastructure;
using MediaLib.Application.Services;
using MediaLib.Shared.Constants;
using MediaLib.Shared.Dto;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

public static class AdminEndpoints
{
    public static IEndpointRouteBuilder MapAdminEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var groupe = app.MapGroup("/api/admin/utilisateurs")
            .WithTags("Administration")
            .RequireAuthorization(Politiques.EstAdmin);

        groupe.MapGet("", async (IAdminService service, CancellationToken ct) =>
                TypedResults.Ok(await service.ListerUtilisateursAsync(ct).ConfigureAwait(false)))
            .WithName("ListerUtilisateurs")
            .WithSummary("Liste des comptes (Admin)")
            .Produces<List<UtilisateurAdminDto>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        groupe.MapPut("/{id}/role", async (
                string id,
                ChangerRoleRequest demande,
                IAdminService service,
                HttpContext context,
                CancellationToken ct) =>
            {
                var resultat = await service
                    .ChangerRoleAsync(id, demande.Role, ct)
                    .ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.NoContent()
                    : resultat.Erreur!.Problem(context);
            })
            .WithName("ChangerRole")
            .WithSummary("Changer le rôle d'un compte (Admin)")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        groupe.MapPost("/{id}/desactiver", async (
                string id,
                IAdminService service,
                HttpContext context,
                CancellationToken ct) =>
            {
                var resultat = await service.DesactiverAsync(id, ct).ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.NoContent()
                    : resultat.Erreur!.Problem(context);
            })
            .WithName("DesactiverUtilisateur")
            .WithSummary("Désactiver un compte et révoquer ses jetons (Admin)")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        groupe.MapPost("/{id}/reactiver", async (
                string id,
                IAdminService service,
                HttpContext context,
                CancellationToken ct) =>
            {
                var resultat = await service.ReactiverAsync(id, ct).ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.NoContent()
                    : resultat.Erreur!.Problem(context);
            })
            .WithName("ReactiverUtilisateur")
            .WithSummary("Réactiver un compte (Admin)")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        groupe.MapDelete("/{id}", async (
                string id,
                IAdminService service,
                HttpContext context,
                CancellationToken ct) =>
            {
                var utilisateurIdCourant = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                if (utilisateurIdCourant is null)
                {
                    return TypedResults.Unauthorized();
                }

                var resultat = await service
                    .SupprimerAsync(id, utilisateurIdCourant, ct)
                    .ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.NoContent()
                    : resultat.Erreur!.Problem(context);
            })
            .WithName("SupprimerUtilisateur")
            .WithSummary("Supprimer un compte (Admin)")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }
}
