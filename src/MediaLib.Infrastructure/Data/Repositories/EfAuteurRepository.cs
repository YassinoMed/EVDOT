namespace MediaLib.Infrastructure.Data.Repositories;

using MediaLib.Application.Ports;
using MediaLib.Domain.Entities;
using Microsoft.EntityFrameworkCore;

public sealed class EfAuteurRepository : IAuteurRepository
{
    private readonly AppDbContext _db;

    public EfAuteurRepository(AppDbContext db) => _db = db;

    public Task<Auteur?> TrouverParIdAsync(int id, CancellationToken ct = default) =>
        _db.Auteurs.FirstOrDefaultAsync(auteur => auteur.Id == id, ct);

    public Task<bool> ExisteAsync(int id, CancellationToken ct = default) =>
        _db.Auteurs.AnyAsync(auteur => auteur.Id == id, ct);

    public Task<List<Auteur>> ListeAsync(CancellationToken ct = default) =>
        _db.Auteurs.AsNoTracking().ToListAsync(ct);

    public Task<int> CompterLivresAsync(int auteurId, CancellationToken ct = default) =>
        _db.Livres.CountAsync(livre => livre.AuteurId == auteurId, ct);

    public Task AjouterAsync(Auteur auteur, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(auteur);
        _db.Auteurs.Add(auteur);
        return Task.CompletedTask;
    }

    public void Supprimer(Auteur auteur)
    {
        ArgumentNullException.ThrowIfNull(auteur);
        _db.Auteurs.Remove(auteur);
    }
}
