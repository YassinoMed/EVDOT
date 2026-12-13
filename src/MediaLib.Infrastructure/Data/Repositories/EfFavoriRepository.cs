namespace MediaLib.Infrastructure.Data.Repositories;

using MediaLib.Application.Ports;
using MediaLib.Domain.Entities;
using Microsoft.EntityFrameworkCore;

public sealed class EfFavoriRepository : IFavoriRepository
{
    private readonly AppDbContext _db;

    public EfFavoriRepository(AppDbContext db) => _db = db;

    public Task<Favori?> TrouverAsync(
        string utilisateurId,
        int livreId,
        CancellationToken ct = default) =>
        _db.Favoris.FirstOrDefaultAsync(favori =>
            favori.UtilisateurId == utilisateurId && favori.LivreId == livreId, ct);

    public Task<bool> ExisteAsync(
        string utilisateurId,
        int livreId,
        CancellationToken ct = default) =>
        _db.Favoris.AnyAsync(favori =>
            favori.UtilisateurId == utilisateurId && favori.LivreId == livreId, ct);

    public Task<List<Favori>> ParUtilisateurAsync(
        string utilisateurId,
        CancellationToken ct = default) =>
        _db.Favoris
            .AsNoTracking()
            .Where(favori => favori.UtilisateurId == utilisateurId)
            .ToListAsync(ct);

    public Task<List<Favori>> ListerTousAsync(CancellationToken ct = default) =>
        _db.Favoris.AsNoTracking().ToListAsync(ct);

    public Task<int> CompterParUtilisateurAsync(
        string utilisateurId,
        CancellationToken ct = default) =>
        _db.Favoris.CountAsync(favori => favori.UtilisateurId == utilisateurId, ct);

    public Task AjouterAsync(Favori favori, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(favori);
        _db.Favoris.Add(favori);
        return Task.CompletedTask;
    }

    public void Supprimer(Favori favori)
    {
        ArgumentNullException.ThrowIfNull(favori);
        _db.Favoris.Remove(favori);
    }
}
