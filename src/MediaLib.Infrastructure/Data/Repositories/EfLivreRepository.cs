namespace MediaLib.Infrastructure.Data.Repositories;

using MediaLib.Application.Ports;
using MediaLib.Domain.Entities;
using MediaLib.Shared.Dto;
using Microsoft.EntityFrameworkCore;

public sealed class EfLivreRepository : ILivreRepository
{
    private readonly AppDbContext _db;

    public EfLivreRepository(AppDbContext db) => _db = db;

    public Task<Livre?> TrouverParIdAsync(int id, CancellationToken ct = default) =>
        _db.Livres.FirstOrDefaultAsync(livre => livre.Id == id, ct);

    public Task<Livre?> TrouverParIsbnAsync(string isbn, CancellationToken ct = default) =>
        // Comparaison sur le value object entier : traduisible grâce au convertisseur Isbn -> string.
        _db.Livres.FirstOrDefaultAsync(
            livre => livre.Isbn == Domain.ValueObjects.Isbn.FromValue(isbn),
            ct);

    public Task<List<Livre>> ListeAsync(CancellationToken ct = default) =>
        _db.Livres.AsNoTracking().ToListAsync(ct);

    public Task AjouterAsync(Livre livre, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(livre);
        _db.Livres.Add(livre);
        return Task.CompletedTask;
    }

    public void Supprimer(Livre livre)
    {
        ArgumentNullException.ThrowIfNull(livre);
        _db.Livres.Remove(livre);
    }

    public Task<int> CompterAsync(CancellationToken ct = default) =>
        _db.Livres.CountAsync(ct);

    public async Task<(List<Livre> Items, int Total)> RechercherAsync(
        LivreFiltre filtre,
        CancellationToken ct = default)
    {
        var requete = _db.Livres.AsNoTracking();

        // FTS5 (SQLite) : la recherche plein texte est indexée et paginée côté base.
        if (!string.IsNullOrWhiteSpace(filtre.Titre) && _db.Database.IsSqlite())
        {
            var ids = await RechercherIdsFtsAsync(filtre.Titre!.Trim(), ct).ConfigureAwait(false);
            requete = requete.Where(livre => ids.Contains(livre.Id));
        }
        else if (!string.IsNullOrWhiteSpace(filtre.Titre))
        {
            var titre = filtre.Titre!.Trim();
            requete = requete.Where(livre => livre.Titre.Contains(titre, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(filtre.Auteur))
        {
            var auteur = filtre.Auteur!.Trim();
            requete = requete.Where(livre => _db.Auteurs.Any(item =>
                item.Id == livre.AuteurId
                && (item.Prenom + " " + item.Nom).Contains(auteur, StringComparison.OrdinalIgnoreCase)));
        }

        if (filtre.CategorieId is { } categorieId)
        {
            requete = requete.Where(livre => livre.CategorieId == categorieId);
        }

        var total = await requete.CountAsync(ct).ConfigureAwait(false);

        requete = Trier(requete, filtre.Tri ?? "titre", filtre.Sens == "desc");

        var items = await requete
            .Skip((filtre.Page - 1) * filtre.Taille)
            .Take(filtre.Taille)
            .ToListAsync(ct)
            .ConfigureAwait(false);

        return (items, total);
    }

    private IQueryable<Livre> Trier(IQueryable<Livre> requete, string tri, bool descendant)
    {
        var triNormalise = tri.Trim().ToLowerInvariant();
        if (triNormalise is not ("titre" or "auteur" or "annee" or "disponibilites"))
        {
            triNormalise = "titre";
        }

        return (triNormalise, descendant) switch
        {
            ("auteur", true) => requete
                .OrderByDescending(livre => _db.Auteurs
                    .Where(item => item.Id == livre.AuteurId)
                    .Select(item => item.Prenom + " " + item.Nom)
                    .FirstOrDefault())
                .ThenBy(livre => livre.Id),
            ("auteur", false) => requete
                .OrderBy(livre => _db.Auteurs
                    .Where(item => item.Id == livre.AuteurId)
                    .Select(item => item.Prenom + " " + item.Nom)
                    .FirstOrDefault())
                .ThenBy(livre => livre.Id),
            ("annee", true) => requete
                .OrderByDescending(livre => livre.AnneePublication)
                .ThenBy(livre => livre.Id),
            ("annee", false) => requete
                .OrderBy(livre => livre.AnneePublication)
                .ThenBy(livre => livre.Id),
            ("disponibilites", true) => requete
                .OrderByDescending(livre => livre.NombreDisponibles)
                .ThenBy(livre => livre.Id),
            ("disponibilites", false) => requete
                .OrderBy(livre => livre.NombreDisponibles)
                .ThenBy(livre => livre.Id),
            (_, true) => requete
                .OrderByDescending(livre => livre.Titre)
                .ThenBy(livre => livre.Id),
            _ => requete
                .OrderBy(livre => livre.Titre)
                .ThenBy(livre => livre.Id),
        };
    }

    /// <summary>
    /// Recherche FTS5 avec requête neutralisée (termes entre guillemets, paramétrée, limitée à 500 résultats).
    /// Retourne une liste vide si la table virtuelle n'existe pas (base avant migration).
    /// </summary>
    private async Task<List<int>> RechercherIdsFtsAsync(string termes, CancellationToken ct)
    {
        var requeteFts = string.Join(
            ' ',
            termes
                .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Take(8)
                .Select(terme => $"\"{terme.Replace("\"", string.Empty)}\""));
        if (requeteFts.Length == 0)
        {
            return [];
        }

        try
        {
            return await _db.Database
                .SqlQuery<int>(
                    $"SELECT rowid AS Value FROM LivresFts WHERE LivresFts MATCH {requeteFts} ORDER BY rank LIMIT 500")
                .ToListAsync(ct)
                .ConfigureAwait(false);
        }
        catch (Microsoft.Data.Sqlite.SqliteException)
        {
            return [];
        }
    }
}
