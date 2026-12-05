namespace MediaLib.Infrastructure.Services;

using MediaLib.Application.Exceptions;
using MediaLib.Application.Ports;
using MediaLib.Domain.Entities;
using MediaLib.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

public sealed class EfRefreshTokenStore : IRefreshTokenStore
{
    private readonly AppDbContext _db;
    private readonly IClock _clock;

    public EfRefreshTokenStore(AppDbContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    public Task<RefreshToken?> TrouverParEmpreinteAsync(
        string empreinte,
        CancellationToken ct = default) =>
        _db.RefreshTokens
            .AsNoTracking()
            .FirstOrDefaultAsync(jeton => jeton.TokenHash == empreinte, ct);

    public async Task EnregistrerAsync(RefreshToken jeton, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(jeton);
        _db.RefreshTokens.Add(jeton);
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    public async Task ConsommerAsync(
        RefreshToken jetonConsomme,
        RefreshToken nouveauJeton,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(jetonConsomme);
        ArgumentNullException.ThrowIfNull(nouveauJeton);

        if (jetonConsomme.UtilisateurId != nouveauJeton.UtilisateurId
            || jetonConsomme.Famille != nouveauJeton.Famille)
        {
            throw new ArgumentException(
                "Le nouveau jeton doit appartenir au même utilisateur et à la même famille.",
                nameof(nouveauJeton));
        }

        var maintenant = _clock.UtcNow;
        await using var transaction = await _db.Database.BeginTransactionAsync(ct).ConfigureAwait(false);
        try
        {
            var nombreModifie = await _db.RefreshTokens
                .Where(jeton =>
                    jeton.Id == jetonConsomme.Id
                    && jeton.Revoque == null
                    && jeton.Expire > maintenant)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(jeton => jeton.Revoque, maintenant),
                    ct)
                .ConfigureAwait(false);

            if (nombreModifie != 1)
            {
                throw new ConcurrencyException();
            }

            _db.RefreshTokens.Add(nouveauJeton);
            await _db.SaveChangesAsync(ct).ConfigureAwait(false);
            await transaction.CommitAsync(ct).ConfigureAwait(false);
        }
        catch
        {
            await transaction.RollbackAsync(ct).ConfigureAwait(false);
            throw;
        }
    }

    public async Task RevoquerFamilleAsync(Guid famille, CancellationToken ct = default)
    {
        var maintenant = _clock.UtcNow;
        await _db.RefreshTokens
            .Where(jeton => jeton.Famille == famille && jeton.Revoque == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(jeton => jeton.Revoque, maintenant),
                ct)
            .ConfigureAwait(false);
    }

    public async Task RevoquerTousUtilisateurAsync(
        string utilisateurId,
        CancellationToken ct = default)
    {
        var maintenant = _clock.UtcNow;
        await _db.RefreshTokens
            .Where(jeton => jeton.UtilisateurId == utilisateurId && jeton.Revoque == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(jeton => jeton.Revoque, maintenant),
                ct)
            .ConfigureAwait(false);
    }
}
