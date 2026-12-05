namespace MediaLib.Infrastructure.Data.Repositories;

using MediaLib.Application.Ports;
using MediaLib.Domain.Entities;
using Microsoft.EntityFrameworkCore;

public sealed class EfNotificationRepository : INotificationRepository
{
    private readonly AppDbContext _db;

    public EfNotificationRepository(AppDbContext db) => _db = db;

    public Task<Notification?> TrouverParIdAsync(int id, CancellationToken ct = default) =>
        _db.Notifications.FirstOrDefaultAsync(notification => notification.Id == id, ct);

    public async Task<List<Notification>> ParUtilisateurAsync(
        string utilisateurId,
        bool nonLuesSeulement,
        int limite,
        CancellationToken ct = default)
    {
        var requete = _db.Notifications
            .AsNoTracking()
            .Where(notification => notification.UtilisateurId == utilisateurId);

        if (nonLuesSeulement)
        {
            requete = requete.Where(notification => notification.DateLecture == null);
        }

        return await requete
            .OrderByDescending(notification => notification.DateCreation)
            .Take(limite)
            .ToListAsync(ct)
            .ConfigureAwait(false);
    }

    public Task<int> CompterNonLuesAsync(string utilisateurId, CancellationToken ct = default) =>
        _db.Notifications.CountAsync(
            notification => notification.UtilisateurId == utilisateurId && notification.DateLecture == null,
            ct);

    public Task<int> CompterAsync(string utilisateurId, CancellationToken ct = default) =>
        _db.Notifications.CountAsync(
            notification => notification.UtilisateurId == utilisateurId,
            ct);

    public Task AjouterAsync(Notification notification, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(notification);
        _db.Notifications.Add(notification);
        return Task.CompletedTask;
    }

    public Task AjouterRangeAsync(
        IReadOnlyCollection<Notification> notifications,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(notifications);
        _db.Notifications.AddRange(notifications);
        return Task.CompletedTask;
    }
}
