namespace MediaLib.Api.Features.Notifications;

using System.Security.Claims;
using MediaLib.Api.Infrastructure;
using MediaLib.Application.Services;
using MediaLib.Domain;
using MediaLib.Shared.Constants;
using MediaLib.Shared.Dto;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

public static class NotificationsEndpoints
{
    public static IEndpointRouteBuilder MapNotificationsEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var groupe = app.MapGroup("/api/notifications").WithTags("Notifications");

        groupe.MapGet("", async (
                bool? nonLues,
                int? limite,
                INotificationService service,
                ClaimsPrincipal principal,
                HttpContext context,
                CancellationToken ct) =>
            {
                var utilisateurId = principal.UtilisateurId();
                if (string.IsNullOrWhiteSpace(utilisateurId))
                {
                    return ErreurMetier.NonAuthentifie.Problem(context);
                }

                var notifications = await service
                    .MesNotificationsAsync(
                        utilisateurId,
                        nonLues == true,
                        limite is >= 1 and <= 100 ? limite.Value : 50,
                        ct)
                    .ConfigureAwait(false);
                return TypedResults.Ok(notifications);
            })
            .RequireAuthorization(Politiques.PeutEmprunter)
            .WithName("MesNotifications")
            .WithSummary("Mes notifications (50 dernières par défaut)")
            .Produces<List<NotificationDto>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        groupe.MapGet("/compte", async (
                INotificationService service,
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
                    await service.CompterAsync(utilisateurId, ct).ConfigureAwait(false));
            })
            .RequireAuthorization(Politiques.PeutEmprunter)
            .WithName("CompterNotifications")
            .WithSummary("Nombre de notifications non lues")
            .Produces<NotificationCompteDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        groupe.MapPost("/{id:int}/lire", async (
                int id,
                INotificationService service,
                ClaimsPrincipal principal,
                HttpContext context,
                CancellationToken ct) =>
            {
                var utilisateurId = principal.UtilisateurId();
                if (string.IsNullOrWhiteSpace(utilisateurId))
                {
                    return ErreurMetier.NonAuthentifie.Problem(context);
                }

                var resultat = await service.MarquerLueAsync(id, utilisateurId, ct).ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.NoContent()
                    : resultat.Erreur!.Problem(context);
            })
            .RequireAuthorization(Politiques.PeutEmprunter)
            .WithName("MarquerNotificationLue")
            .WithSummary("Marquer une notification comme lue")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        groupe.MapPost("/lire-tout", async (
                INotificationService service,
                ClaimsPrincipal principal,
                HttpContext context,
                CancellationToken ct) =>
            {
                var utilisateurId = principal.UtilisateurId();
                if (string.IsNullOrWhiteSpace(utilisateurId))
                {
                    return ErreurMetier.NonAuthentifie.Problem(context);
                }

                var resultat = await service
                    .MarquerToutesLuesAsync(utilisateurId, ct)
                    .ConfigureAwait(false);
                return resultat.EstSucces
                    ? TypedResults.NoContent()
                    : resultat.Erreur!.Problem(context);
            })
            .RequireAuthorization(Politiques.PeutEmprunter)
            .WithName("MarquerToutesNotificationsLues")
            .WithSummary("Marquer toutes les notifications comme lues")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        return app;
    }
}
