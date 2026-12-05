namespace MediaLib.Infrastructure.Data;

using MediaLib.Application.Exceptions;
using MediaLib.Application.Ports;
using MediaLib.Infrastructure.Data.Repositories;
using Microsoft.EntityFrameworkCore;

public sealed class EfUnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _db;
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

    public EfUnitOfWork(AppDbContext db) => _db = db;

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
        try
        {
            return await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new ConcurrencyException(exception.Message, exception);
        }
    }

    public void Clear() => _db.ChangeTracker.Clear();

    public void Dispose() => _db.Dispose();
}
