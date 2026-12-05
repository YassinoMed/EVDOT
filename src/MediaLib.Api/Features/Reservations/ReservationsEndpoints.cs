namespace MediaLib.Api.Features.Reservations;

using System.Security.Claims;
using MediaLib.Api.Infrastructure;
using MediaLib.Application.Services;
using MediaLib.Domain;
using MediaLib.Shared.Constants;
using MediaLib.Shared.Dto;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

public static class ReservationsEndpoints
{
    public static IEndpointRouteBuilder MapReservationsEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var groupe = app.MapGroup("/api/reservations").WithTags("Reservations");

        groupe.MapPost("", async (
                ReservationCreer demande,
                IReservationService service,
                ClaimsPrincipal principal,
                HttpContext context,
                CancellationToken ct) =>
            {
                var utilisateurId = principal.UtilisateurId();
                if (string.IsNullOrWhiteSpace(utilisateurId))
                {
                    return ErreurMetier.NonAuthentifie.Problem(context);
                }

                var resultat = await service.CreerAsync(utilisateurId, demande, ct).ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.Created($"/api/reservations/{resultat.Valeur!.Id}", resultat.Valeur)
                    : resultat.Erreur!.Problem(context);
            })
            .RequireAuthorization(Politiques.PeutEmprunter)
            .WithName("CreerReservation")
            .WithSummary("Réserver un livre (3 réservations actives maximum)")
            .Produces<ReservationDto>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        groupe.MapGet("/moi", async (
                IReservationService service,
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
                    await service.MesReservationsAsync(utilisateurId, ct).ConfigureAwait(false));
            })
            .RequireAuthorization(Politiques.PeutEmprunter)
            .WithName("MesReservations")
            .WithSummary("Mes réservations")
            .Produces<List<ReservationDto>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        groupe.MapDelete("/{id:int}", async (
                int id,
                IReservationService service,
                ClaimsPrincipal principal,
                HttpContext context,
                CancellationToken ct) =>
            {
                var utilisateurId = principal.UtilisateurId();
                if (string.IsNullOrWhiteSpace(utilisateurId))
                {
                    return ErreurMetier.NonAuthentifie.Problem(context);
                }

                var peutGererCatalogue = principal.IsInRole(Roles.Bibliothecaire)
                    || principal.IsInRole(Roles.Admin);
                var resultat = await service
                    .AnnulerAsync(id, utilisateurId, peutGererCatalogue, ct)
                    .ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.NoContent()
                    : resultat.Erreur!.Problem(context);
            })
            .RequireAuthorization(Politiques.PeutEmprunter)
            .WithName("AnnulerReservation")
            .WithSummary("Annuler une réservation propre")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        groupe.MapGet("", async (
                bool? actives,
                IReservationService service,
                CancellationToken ct) =>
                TypedResults.Ok(
                    await service.ListerAsync(actives == true, ct).ConfigureAwait(false)))
            .RequireAuthorization(Politiques.PeutGererCatalogue)
            .WithName("ListerReservations")
            .WithSummary("File d'attente des réservations (Bibliothecaire ou Admin)")
            .Produces<List<ReservationAdminDto>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        return app;
    }
}
