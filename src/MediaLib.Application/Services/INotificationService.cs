namespace MediaLib.Application.Services;

using MediaLib.Domain;
using MediaLib.Shared.Dto;

public interface INotificationService
{
    Task<List<NotificationDto>> MesNotificationsAsync(
        string utilisateurId,
        bool nonLuesSeulement,
        int limite,
        CancellationToken ct = default);

    Task<NotificationCompteDto> CompterAsync(string utilisateurId, CancellationToken ct = default);

    Task<Resultat<bool>> MarquerLueAsync(int id, string utilisateurId, CancellationToken ct = default);

    Task<Resultat<bool>> MarquerToutesLuesAsync(string utilisateurId, CancellationToken ct = default);
}
