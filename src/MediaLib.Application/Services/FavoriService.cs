namespace MediaLib.Application.Services;

using MediaLib.Application.Observabilite;
using MediaLib.Application.Ports;
using MediaLib.Domain;
using MediaLib.Domain.Entities;
using MediaLib.Shared.Dto;

public sealed class FavoriService : IFavoriService
{
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;

    public FavoriService(IUnitOfWork uow, IClock clock)
    {
        _uow = uow;
        _clock = clock;
    }

    public async Task<List<FavoriDto>> MesFavorisAsync(
        string utilisateurId,
        CancellationToken ct = default)
    {
        var favoris = await _uow.Favoris.ParUtilisateurAsync(utilisateurId, ct).ConfigureAwait(false);
        if (favoris.Count == 0)
        {
            return [];
        }

        var livres = await _uow.Livres.ListeAsync(ct).ConfigureAwait(false);
        var auteurs = await _uow.Auteurs.ListeAsync(ct).ConfigureAwait(false);
        var categories = await _uow.Categories.ListeAsync(ct).ConfigureAwait(false);
        var livreParId = livres.ToDictionary(livre => livre.Id);
        var auteurParId = auteurs.ToDictionary(auteur => auteur.Id);
        var categorieParId = categories.ToDictionary(categorie => categorie.Id);

        return favoris
            .Where(favori => livreParId.ContainsKey(favori.LivreId))
            .OrderBy(favori => favori.DateAjout)
            .Select(favori =>
            {
                var livre = livreParId[favori.LivreId];
                return new FavoriDto(
                    livre.Id,
                    livre.Titre,
                    auteurParId.GetValueOrDefault(livre.AuteurId)?.NomComplet ?? string.Empty,
                    categorieParId.GetValueOrDefault(livre.CategorieId)?.Libelle ?? string.Empty,
                    livre.CouvertureUrl,
                    livre.NombreDisponibles,
                    favori.DateAjout);
            })
            .ToList();
    }

    public async Task<Resultat<bool>> AjouterAsync(
        string utilisateurId,
        int livreId,
        CancellationToken ct = default)
    {
        if (await _uow.Livres.TrouverParIdAsync(livreId, ct).ConfigureAwait(false) is null)
        {
            return Resultat<bool>.Echec(ErreurMetier.LivreIntrouvable);
        }

        if (await _uow.Favoris.ExisteAsync(utilisateurId, livreId, ct).ConfigureAwait(false))
        {
            return Resultat<bool>.Succes(true);
        }

        await _uow.Favoris
            .AjouterAsync(new Favori(0, utilisateurId, livreId, _clock.UtcNow), ct)
            .ConfigureAwait(false);
        await _uow.EnregistrerAsync(ct).ConfigureAwait(false);
        MetriquesMetier.FavoriAjoute();
        return Resultat<bool>.Succes(true);
    }

    public async Task<Resultat<bool>> SupprimerAsync(
        string utilisateurId,
        int livreId,
        CancellationToken ct = default)
    {
        var favori = await _uow.Favoris.TrouverAsync(utilisateurId, livreId, ct).ConfigureAwait(false);
        if (favori is null)
        {
            return Resultat<bool>.Echec(ErreursMetier.FavoriIntrouvable);
        }

        _uow.Favoris.Supprimer(favori);
        await _uow.EnregistrerAsync(ct).ConfigureAwait(false);
        return Resultat<bool>.Succes(true);
    }
}
