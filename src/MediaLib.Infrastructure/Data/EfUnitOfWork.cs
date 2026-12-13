namespace MediaLib.Infrastructure.Data;

using MediaLib.Application.Exceptions;
using MediaLib.Application.Ports;
using MediaLib.Domain.Entities;
using MediaLib.Infrastructure.Data.Repositories;
using MediaLib.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

public sealed class EfUnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _db;
    private readonly INotificationEmailCanal? _notificationEmailCanal;
    private ILivreRepository? _livres;
    private IAuteurRepository? _auteurs;
    private ICategorieRepository? _categories;
    private IEmpruntRepository? _emprunts;
    private IRefreshTokenRepository? _refreshTokens;
    private IReservationRepository? _reservations;
    private INotificationRepository? _notifications;
    private IAmendeRepository? _amendes;
    private IFavoriRepository? _favoris;
    private IAvisRepository? _avis;
    private IExemplaireRepository? _exemplaires;
    private IJournalAuditRepository? _journalAudit;

    public EfUnitOfWork(AppDbContext db, INotificationEmailCanal? notificationEmailCanal = null)
    {
        _db = db;
        _notificationEmailCanal = notificationEmailCanal;
    }

    public ILivreRepository Livres => _livres ??= new EfLivreRepository(_db);
    public IAuteurRepository Auteurs => _auteurs ??= new EfAuteurRepository(_db);
    public ICategorieRepository Categories => _categories ??= new EfCategorieRepository(_db);
    public IEmpruntRepository Emprunts => _emprunts ??= new EfEmpruntRepository(_db);
    public IRefreshTokenRepository RefreshTokens => _refreshTokens ??= new EfRefreshTokenRepository(_db);
    public IReservationRepository Reservations => _reservations ??= new EfReservationRepository(_db);
    public INotificationRepository Notifications => _notifications ??= new EfNotificationRepository(_db);
    public IAmendeRepository Amendes => _amendes ??= new EfAmendeRepository(_db);
    public IFavoriRepository Favoris => _favoris ??= new EfFavoriRepository(_db);
    public IAvisRepository Avis => _avis ??= new EfAvisRepository(_db);
    public IExemplaireRepository Exemplaires => _exemplaires ??= new EfExemplaireRepository(_db);
    public IJournalAuditRepository JournalAudit => _journalAudit ??= new EfJournalAuditRepository(_db);

    public async Task<int> EnregistrerAsync(CancellationToken ct = default)
    {
        var nouvellesNotifications = _notificationEmailCanal is null
            ? []
            : _db.ChangeTracker
                .Entries<Notification>()
                .Where(entry => entry.State == EntityState.Added)
                .Select(entry => new NotificationEmailDemande(
                    entry.Entity.UtilisateurId,
                    entry.Entity.Type,
                    entry.Entity.Titre,
                    entry.Entity.Message,
                    entry.Entity.Lien))
                .ToList();

        try
        {
            var ecrits = await _db.SaveChangesAsync(ct).ConfigureAwait(false);
            foreach (var notification in nouvellesNotifications)
            {
                _notificationEmailCanal?.Enfiler(notification);
            }

            return ecrits;
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new ConcurrencyException(exception.Message, exception);
        }
        catch (DbUpdateException exception) when (EstViolationUnique(exception))
        {
            // Course « vérifier puis insérer » perdue (favoris, ISBN, code-barres, avis…) :
            // la ressource a été créée simultanément → 409 métier plutôt qu'une erreur 500.
            throw new ConcurrencyException(exception.Message, exception);
        }
    }

    /// <summary>Détecte une violation d'unicité SQLite (19) ou SQL Server (2601/2627).</summary>
    private static bool EstViolationUnique(DbUpdateException exception)
    {
        if (exception.InnerException is Microsoft.Data.Sqlite.SqliteException sqlite)
        {
            return sqlite.SqliteErrorCode == 19;
        }

        if (exception.InnerException is Microsoft.Data.SqlClient.SqlException sqlServer)
        {
            return sqlServer.Number is 2601 or 2627;
        }

        return false;
    }

    public void Clear() => _db.ChangeTracker.Clear();

    public void Dispose() => _db.Dispose();
}
