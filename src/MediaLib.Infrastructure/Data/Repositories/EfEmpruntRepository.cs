namespace MediaLib.Infrastructure.Data.Repositories;

using MediaLib.Application.Ports;
using MediaLib.Domain.Entities;
using Microsoft.EntityFrameworkCore;

public sealed class EfEmpruntRepository : IEmpruntRepository
{
    private readonly AppDbContext _db;

    public EfEmpruntRepository(AppDbContext db) => _db = db;

    public Task<Emprunt?> TrouverParIdAsync(int id, CancellationToken ct = default) =>
        _db.Emprunts.FirstOrDefaultAsync(emprunt => emprunt.Id == id, ct);

    public Task<List<Emprunt>> ParUtilisateurAsync(string utilisateurId, CancellationToken ct = default) =>
        _db.Emprunts
            .AsNoTracking()
            .Where(emprunt => emprunt.UtilisateurId == utilisateurId)
            .ToListAsync(ct);

    public Task<int> CompterEnCoursParUtilisateurAsync(string utilisateurId, CancellationToken ct = default) =>
        _db.Emprunts.CountAsync(
            emprunt => emprunt.UtilisateurId == utilisateurId && emprunt.DateRetourEffective == null,
            ct);

    public Task<int> CompterParLivreAsync(int livreId, CancellationToken ct = default) =>
        _db.Emprunts.CountAsync(emprunt => emprunt.LivreId == livreId, ct);

    public Task<int> CompterEnCoursParLivreAsync(int livreId, CancellationToken ct = default) =>
        _db.Emprunts.CountAsync(
            emprunt => emprunt.LivreId == livreId && emprunt.DateRetourEffective == null,
            ct);

    public async Task<List<Emprunt>> EnRetardAsync(DateTimeOffset maintenant, CancellationToken ct = default)
    {
        // Seul « DateRetourEffective == null » est traduisible en SQL sur SQLite ;
        // la comparaison DateTimeOffset < paramètre est faite en mémoire.
        var requete = _db.Emprunts
            .AsNoTracking()
            .Where(emprunt => emprunt.DateRetourEffective == null);

        if (_db.Database.IsSqlite())
        {
            var liste = await requete.ToListAsync(ct).ConfigureAwait(false);
            return liste.Where(emprunt => emprunt.DateRetourPrevue < maintenant).ToList();
        }

        return await requete
            .Where(emprunt => emprunt.DateRetourPrevue < maintenant)
            .ToListAsync(ct)
            .ConfigureAwait(false);
    }

    public Task<List<Emprunt>> ListeAsync(CancellationToken ct = default) =>
        _db.Emprunts.AsNoTracking().ToListAsync(ct);

    public Task AjouterAsync(Emprunt emprunt, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(emprunt);
        _db.Emprunts.Add(emprunt);
        return Task.CompletedTask;
    }

    public Task<int> CompterAsync(CancellationToken ct = default) =>
        _db.Emprunts.CountAsync(ct);

    public Task<bool> AEmprunteAsync(string utilisateurId, int livreId, CancellationToken ct = default) =>
        _db.Emprunts.AnyAsync(
            e => e.UtilisateurId == utilisateurId && e.LivreId == livreId && e.DateRetourEffective == null,
            ct);

    public Task<int> CompterEnCoursAsync(CancellationToken ct = default) =>
        _db.Emprunts.CountAsync(e => e.DateRetourEffective == null, ct);

    public async Task<int> CompterEnRetardAsync(DateTimeOffset maintenant, CancellationToken ct = default)
    {
        // Même raison que EnRetardAsync : la comparaison DateTimeOffset est faite en mémoire sur SQLite.
        var requete = _db.Emprunts
            .Where(e => e.DateRetourEffective == null);

        if (_db.Database.IsSqlite())
        {
            var liste = await requete.ToListAsync(ct).ConfigureAwait(false);
            return liste.Count(e => e.DateRetourPrevue < maintenant);
        }

        return await requete
            .CountAsync(e => e.DateRetourPrevue < maintenant, ct)
            .ConfigureAwait(false);
    }

    public async Task<(List<Emprunt> Items, int Total)> RechercherAsync(
        int page,
        int taille,
        bool enRetard,
        DateTimeOffset maintenant,
        CancellationToken ct = default)
    {
        // Seul « DateRetourEffective == null » part en SQL : sur SQLite, ni la comparaison
        // DateTimeOffset < paramètre ni ORDER BY sur DateTimeOffset ne sont traduisibles.
        var requete = _db.Emprunts
            .AsNoTracking()
            .Where(e => e.DateRetourEffective == null);

        if (_db.Database.IsSqlite())
        {
            var liste = await requete.ToListAsync(ct).ConfigureAwait(false);
            if (enRetard)
            {
                liste = liste.Where(e => e.DateRetourPrevue < maintenant).ToList();
            }

            var triee = liste
                .OrderBy(e => e.DateRetourPrevue)
                .ThenBy(e => e.Id)
                .ToList();
            return (
                triee.Skip((page - 1) * taille).Take(taille).ToList(),
                triee.Count);
        }

        if (enRetard)
        {
            requete = requete.Where(e => e.DateRetourPrevue < maintenant);
        }

        var total = await requete.CountAsync(ct).ConfigureAwait(false);
        var items = await requete
            .OrderBy(e => e.DateRetourPrevue)
            .ThenBy(e => e.Id)
            .Skip((page - 1) * taille)
            .Take(taille)
            .ToListAsync(ct)
            .ConfigureAwait(false);

        return (items, total);
    }
}
