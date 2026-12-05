namespace MediaLib.Infrastructure.Data.Repositories;

using MediaLib.Application.Ports;
using MediaLib.Domain.Entities;
using Microsoft.EntityFrameworkCore;

public sealed class EfCategorieRepository : ICategorieRepository
{
    private readonly AppDbContext _db;

    public EfCategorieRepository(AppDbContext db) => _db = db;

    public Task<Categorie?> TrouverParIdAsync(int id, CancellationToken ct = default) =>
        _db.Categories.FirstOrDefaultAsync(categorie => categorie.Id == id, ct);

    public Task<bool> ExisteAsync(int id, CancellationToken ct = default) =>
        _db.Categories.AnyAsync(categorie => categorie.Id == id, ct);

    public Task<List<Categorie>> ListeAsync(CancellationToken ct = default) =>
        _db.Categories.AsNoTracking().ToListAsync(ct);

    public Task<int> CompterLivresAsync(int categorieId, CancellationToken ct = default) =>
        _db.Livres.CountAsync(livre => livre.CategorieId == categorieId, ct);

    public Task AjouterAsync(Categorie categorie, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(categorie);
        _db.Categories.Add(categorie);
        return Task.CompletedTask;
    }

    public void Supprimer(Categorie categorie)
    {
        ArgumentNullException.ThrowIfNull(categorie);
        _db.Categories.Remove(categorie);
    }
}
