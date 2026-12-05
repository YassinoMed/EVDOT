namespace MediaLib.Infrastructure.Data.Repositories;

using MediaLib.Application.Ports;
using MediaLib.Domain.Entities;
using Microsoft.EntityFrameworkCore;

public sealed class EfRefreshTokenRepository : IRefreshTokenRepository
{
    private readonly AppDbContext _db;

    public EfRefreshTokenRepository(AppDbContext db) => _db = db;

    public Task<RefreshToken?> TrouverParEmpreinteAsync(string empreinte, CancellationToken ct = default) =>
        _db.RefreshTokens
            .AsNoTracking()
            .FirstOrDefaultAsync(jeton => jeton.TokenHash == empreinte, ct);

    public Task AjouterAsync(RefreshToken jeton, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(jeton);
        _db.RefreshTokens.Add(jeton);
        return Task.CompletedTask;
    }

    public void Supprimer(RefreshToken jeton)
    {
        ArgumentNullException.ThrowIfNull(jeton);
        _db.RefreshTokens.Remove(jeton);
    }

    public Task<List<RefreshToken>> ParUtilisateurAsync(string utilisateurId, CancellationToken ct = default) =>
        _db.RefreshTokens
            .AsNoTracking()
            .Where(jeton => jeton.UtilisateurId == utilisateurId)
            .ToListAsync(ct);
}
