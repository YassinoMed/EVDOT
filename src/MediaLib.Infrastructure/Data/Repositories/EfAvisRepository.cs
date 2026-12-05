namespace MediaLib.Infrastructure.Data.Repositories;

using MediaLib.Application.Ports;
using MediaLib.Domain.Entities;
using Microsoft.EntityFrameworkCore;

public sealed class EfAvisRepository : IAvisRepository
{
    private readonly AppDbContext _db;

    public EfAvisRepository(AppDbContext db) => _db = db;

    public Task<Avis?> TrouverParIdAsync(int id, CancellationToken ct = default) =>
        _db.Avis.FirstOrDefaultAsync(avis => avis.Id == id, ct);

    public Task<List<Avis>> ParLivreApprouvesAsync(int livreId, CancellationToken ct = default) =>
        _db.Avis
            .AsNoTracking()
            .Where(avis => avis.LivreId == livreId && avis.Statut == StatutAvis.Approuve)
            .ToListAsync(ct);

    public Task<List<Avis>> ParUtilisateurAsync(
        string utilisateurId,
        CancellationToken ct = default) =>
        _db.Avis
            .AsNoTracking()
            .Where(avis => avis.UtilisateurId == utilisateurId)
            .ToListAsync(ct);

    public Task<bool> ExisteAsync(
        string utilisateurId,
        int livreId,
        CancellationToken ct = default) =>
        _db.Avis.AnyAsync(avis =>
            avis.UtilisateurId == utilisateurId && avis.LivreId == livreId, ct);

    public async Task<(List<Avis> Items, int Total)> RechercherAsync(
        string? statut,
        int page,
        int taille,
        CancellationToken ct = default)
    {
        var requete = _db.Avis.AsNoTracking();
        if (statut is not null && Enum.TryParse<StatutAvis>(statut, ignoreCase: true, out var statutParse))
        {
            requete = requete.Where(avis => avis.Statut == statutParse);
        }

        var total = await requete.CountAsync(ct).ConfigureAwait(false);
        var items = await requete
            .OrderBy(avis => avis.Statut)
            .ThenByDescending(avis => avis.DateCreation)
            .Skip((page - 1) * taille)
            .Take(taille)
            .ToListAsync(ct)
            .ConfigureAwait(false);
        return (items, total);
    }

    public Task<int> CompterEnAttenteAsync(CancellationToken ct = default) =>
        _db.Avis.CountAsync(avis => avis.Statut == StatutAvis.EnAttente, ct);

    public async Task<(double? Moyenne, int Nombre)> MoyenneParLivreAsync(
        int livreId,
        CancellationToken ct = default)
    {
        var approuves = _db.Avis.Where(avis => avis.LivreId == livreId && avis.Statut == StatutAvis.Approuve);
        var nombre = await approuves.CountAsync(ct).ConfigureAwait(false);
        if (nombre == 0)
        {
            return (null, 0);
        }

        var moyenne = await approuves.AverageAsync(avis => (double)avis.Note, ct).ConfigureAwait(false);
        return (Math.Round(moyenne, 1), nombre);
    }

    public async Task<IReadOnlyDictionary<int, (double Moyenne, int Nombre)>> MoyennesParLivresAsync(
        IReadOnlyCollection<int> livreIds,
        CancellationToken ct = default)
    {
        var donnees = await _db.Avis
            .AsNoTracking()
            .Where(avis => avis.Statut == StatutAvis.Approuve && livreIds.Contains(avis.LivreId))
            .GroupBy(avis => avis.LivreId)
            .Select(groupe => new
            {
                LivreId = groupe.Key,
                Moyenne = groupe.Average(avis => (double)avis.Note),
                Nombre = groupe.Count(),
            })
            .ToListAsync(ct)
            .ConfigureAwait(false);

        return donnees.ToDictionary(
            item => item.LivreId,
            item => (Math.Round(item.Moyenne, 1), item.Nombre));
    }

    public Task AjouterAsync(Avis avis, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(avis);
        _db.Avis.Add(avis);
        return Task.CompletedTask;
    }
}
