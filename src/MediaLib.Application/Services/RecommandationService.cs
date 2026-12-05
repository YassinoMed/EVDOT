namespace MediaLib.Application.Services;

using MediaLib.Application.Ports;
using MediaLib.Domain.Entities;
using MediaLib.Shared.Dto;

/// <summary>
/// Recommandations simples fondées sur l'historique : catégories et auteurs les plus
/// empruntés/favoris, en excluant les livres déjà empruntés et indisponibles.
/// </summary>
public sealed class RecommandationService : IRecommandationService
{
    private readonly IUnitOfWork _uow;

    public RecommandationService(IUnitOfWork uow) => _uow = uow;

    public async Task<List<LivreResume>> PourMembreAsync(
        string utilisateurId,
        int limite,
        CancellationToken ct = default)
    {
        if (limite is < 1 or > 20)
        {
            limite = 6;
        }

        var emprunts = await _uow.Emprunts.ParUtilisateurAsync(utilisateurId, ct).ConfigureAwait(false);
        var favoris = await _uow.Favoris.ParUtilisateurAsync(utilisateurId, ct).ConfigureAwait(false);
        var livres = await _uow.Livres.ListeAsync(ct).ConfigureAwait(false);
        var auteurs = await _uow.Auteurs.ListeAsync(ct).ConfigureAwait(false);
        var categories = await _uow.Categories.ListeAsync(ct).ConfigureAwait(false);

        var livreParId = livres.ToDictionary(livre => livre.Id);
        var auteurParId = auteurs.ToDictionary(auteur => auteur.Id);
        var categorieParId = categories.ToDictionary(categorie => categorie.Id);

        var dejaEmpruntes = emprunts.Select(emprunt => emprunt.LivreId).ToHashSet();
        var categoriesAimees = CompterCategories(emprunts, favoris, livreParId);
        var auteursAimes = CompterAuteurs(emprunts, favoris, livreParId);

        var candidates = livres
            .Where(livre => !dejaEmpruntes.Contains(livre.Id) && livre.NombreDisponibles > 0)
            .Select(livre => new
            {
                Livre = livre,
                Score = (categoriesAimees.GetValueOrDefault(livre.CategorieId) * 2)
                    + (auteursAimes.GetValueOrDefault(livre.AuteurId) * 3),
            })
            .OrderByDescending(item => item.Score)
            .ThenByDescending(item => item.Livre.NombreDisponibles)
            .ThenBy(item => item.Livre.Titre, StringComparer.OrdinalIgnoreCase)
            .Take(limite)
            .ToList();

        return candidates
            .Select(item => new LivreResume(
                item.Livre.Id,
                item.Livre.Titre,
                item.Livre.Isbn.Valeur,
                auteurParId.GetValueOrDefault(item.Livre.AuteurId)?.NomComplet ?? string.Empty,
                categorieParId.GetValueOrDefault(item.Livre.CategorieId)?.Libelle ?? string.Empty,
                item.Livre.AnneePublication,
                item.Livre.NombreDisponibles,
                item.Livre.NombreExemplaires,
                item.Livre.CouvertureUrl))
            .ToList();
    }

    private static Dictionary<int, int> CompterCategories(
        IReadOnlyCollection<Emprunt> emprunts,
        IReadOnlyCollection<Favori> favoris,
        IReadOnlyDictionary<int, Livre> livreParId)
    {
        var compteurs = new Dictionary<int, int>();
        foreach (var livreId in emprunts.Select(emprunt => emprunt.LivreId)
                     .Concat(favoris.Select(favori => favori.LivreId)))
        {
            var livre = livreParId.GetValueOrDefault(livreId);
            if (livre is not null)
            {
                compteurs[livre.CategorieId] = compteurs.GetValueOrDefault(livre.CategorieId) + 1;
            }
        }

        return compteurs;
    }

    private static Dictionary<int, int> CompterAuteurs(
        IReadOnlyCollection<Emprunt> emprunts,
        IReadOnlyCollection<Favori> favoris,
        IReadOnlyDictionary<int, Livre> livreParId)
    {
        var compteurs = new Dictionary<int, int>();
        foreach (var livreId in emprunts.Select(emprunt => emprunt.LivreId)
                     .Concat(favoris.Select(favori => favori.LivreId)))
        {
            var livre = livreParId.GetValueOrDefault(livreId);
            if (livre is not null)
            {
                compteurs[livre.AuteurId] = compteurs.GetValueOrDefault(livre.AuteurId) + 1;
            }
        }

        return compteurs;
    }
}
