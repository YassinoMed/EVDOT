namespace MediaLib.Application.Services;

using MediaLib.Application.Ports;
using MediaLib.Domain;
using MediaLib.Shared.Dto;

public sealed class NotificationService : INotificationService
{
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;

    public NotificationService(IUnitOfWork uow, IClock clock)
    {
        _uow = uow;
        _clock = clock;
    }

    public async Task<List<NotificationDto>> MesNotificationsAsync(
        string utilisateurId,
        bool nonLuesSeulement,
        int limite,
        CancellationToken ct = default)
    {
        if (limite is < 1 or > 100)
        {
            return [];
        }

        var notifications = await _uow.Notifications
            .ParUtilisateurAsync(utilisateurId, nonLuesSeulement, limite, ct)
            .ConfigureAwait(false);

        return notifications
            .OrderByDescending(notification => notification.DateCreation)
            .Select(notification => new NotificationDto(
                notification.Id,
                notification.Type.ToString(),
                notification.Titre,
                notification.Message,
                notification.Lien,
                notification.DateCreation,
                notification.DateLecture))
            .ToList();
    }

    public async Task<NotificationCompteDto> CompterAsync(
        string utilisateurId,
        CancellationToken ct = default)
    {
        var nonLues = await _uow.Notifications
            .CompterNonLuesAsync(utilisateurId, ct)
            .ConfigureAwait(false);
        var total = await _uow.Notifications
            .CompterAsync(utilisateurId, ct)
            .ConfigureAwait(false);
        return new NotificationCompteDto(nonLues, total);
    }

    public async Task<Resultat<bool>> MarquerLueAsync(
        int id,
        string utilisateurId,
        CancellationToken ct = default)
    {
        var notification = await _uow.Notifications.TrouverParIdAsync(id, ct).ConfigureAwait(false);
        if (notification is null || notification.UtilisateurId != utilisateurId)
        {
            return Resultat<bool>.Echec(new ErreurMetier(
                "notification-introuvable", "Notification introuvable",
                "La notification demandée n'existe pas.", 404));
        }

        notification.MarquerLue(_clock.UtcNow);
        await _uow.EnregistrerAsync(ct).ConfigureAwait(false);
        return Resultat<bool>.Succes(true);
    }

    public async Task<Resultat<bool>> MarquerToutesLuesAsync(
        string utilisateurId,
        CancellationToken ct = default)
    {
        var notifications = await _uow.Notifications
            .ParUtilisateurAsync(utilisateurId, nonLuesSeulement: true, limite: 100, ct)
            .ConfigureAwait(false);

        var maintenant = _clock.UtcNow;
        foreach (var notification in notifications)
        {
            notification.MarquerLue(maintenant);
        }

        await _uow.EnregistrerAsync(ct).ConfigureAwait(false);
        return Resultat<bool>.Succes(true);
    }
}
