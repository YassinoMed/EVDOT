namespace MediaLib.Application.Ports;

using MediaLib.Domain.Entities;

public interface INotificationRepository
{
    Task<Notification?> TrouverParIdAsync(int id, CancellationToken ct = default);
    Task<List<Notification>> ParUtilisateurAsync(
        string utilisateurId,
        bool nonLuesSeulement,
        int limite,
        CancellationToken ct = default);
    Task<int> CompterNonLuesAsync(string utilisateurId, CancellationToken ct = default);
    Task<int> CompterAsync(string utilisateurId, CancellationToken ct = default);
    Task AjouterAsync(Notification notification, CancellationToken ct = default);
    Task AjouterRangeAsync(
        IReadOnlyCollection<Notification> notifications,
        CancellationToken ct = default);
}
