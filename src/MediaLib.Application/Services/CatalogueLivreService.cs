namespace MediaLib.Application.Services;

using MediaLib.Application.Observabilite;
using MediaLib.Application.Ports;
using MediaLib.Domain;
using MediaLib.Domain.Entities;
using MediaLib.Domain.ValueObjects;
using MediaLib.Shared.Dto;

public sealed class CatalogueLivreService : ILivreService
{
    private readonly IUnitOfWork _uow;

    public CatalogueLivreService(IUnitOfWork uow) => _uow = uow;

    public async Task<Resultat<PagedResult<LivreResume>>> RechercherAsync(
        LivreFiltre filtre,
        CancellationToken ct = default)
    {
        if (filtre.Page < 1 || filtre.Taille is < 1 or > 100)
        {
            return Resultat<PagedResult<LivreResume>>.Echec(ErreurMetier.ParametreInvalide);
        }

        if (!TryNormaliserTri(filtre.Tri, filtre.Sens, out _, out _))
        {
            return Resultat<PagedResult<LivreResume>>.Echec(ErreurMetier.ParametreInvalide);
        }

        // Pagination côté données : la base ne renvoie que la page demandée.
        var (pageLivres, total) = await _uow.Livres.RechercherAsync(filtre, ct);

        var auteurIds = pageLivres.Select(livre => livre.AuteurId).Distinct().ToList();
        var categorieIds = pageLivres.Select(livre => livre.CategorieId).Distinct().ToList();
        var auteurParId = (await _uow.Auteurs.ListeAsync(ct))
            .Where(auteur => auteurIds.Contains(auteur.Id))
            .ToDictionary(auteur => auteur.Id);
        var categorieParId = (await _uow.Categories.ListeAsync(ct))
            .Where(categorie => categorieIds.Contains(categorie.Id))
            .ToDictionary(categorie => categorie.Id);

        var livreIds = pageLivres.Select(livre => livre.Id).ToList();
        var moyennes = livreIds.Count == 0
            ? new Dictionary<int, (double Moyenne, int Nombre)>()
            : (await _uow.Avis.MoyennesParLivresAsync(livreIds, ct))
                .ToDictionary(pair => pair.Key, pair => pair.Value);

        var items = pageLivres.Select(livre => new LivreResume(
            livre.Id,
            livre.Titre,
            livre.Isbn.Valeur,
            auteurParId.TryGetValue(livre.AuteurId, out var auteur) ? auteur.NomComplet : string.Empty,
            categorieParId.TryGetValue(livre.CategorieId, out var categorie) ? categorie.Libelle : string.Empty,
            livre.AnneePublication,
            livre.NombreDisponibles,
            livre.NombreExemplaires,
            livre.CouvertureUrl,
            moyennes.TryGetValue(livre.Id, out var moyenne) ? moyenne.Moyenne : null)).ToList();

        return Resultat<PagedResult<LivreResume>>.Succes(
            new PagedResult<LivreResume>(items, filtre.Page, filtre.Taille, total));
    }

    public async Task<Resultat<LivreDetail>> ObtenirAsync(int id, CancellationToken ct = default)
    {
        var livre = await _uow.Livres.TrouverParIdAsync(id, ct);
        if (livre is null)
        {
            return Resultat<LivreDetail>.Echec(ErreurMetier.LivreIntrouvable);
        }

        var auteur = await _uow.Auteurs.TrouverParIdAsync(livre.AuteurId, ct);
        var categorie = await _uow.Categories.TrouverParIdAsync(livre.CategorieId, ct);
        var (moyenne, nombreAvis) = await _uow.Avis.MoyenneParLivreAsync(livre.Id, ct);

        return Resultat<LivreDetail>.Succes(new LivreDetail(
            livre.Id,
            livre.Titre,
            livre.Isbn.Valeur,
            livre.Resume,
            livre.AnneePublication,
            livre.NombreExemplaires,
            livre.NombreDisponibles,
            livre.CouvertureUrl,
            livre.AuteurId,
            auteur?.NomComplet ?? string.Empty,
            livre.CategorieId,
            categorie?.Libelle ?? string.Empty,
            moyenne,
            nombreAvis));
    }

    public async Task<Resultat<LivreDetail>> CreerAsync(LivreCreer dto, CancellationToken ct = default)
    {
        var isbn = Isbn.Creer(dto.Isbn);
        if (!isbn.EstSucces)
        {
            return Resultat<LivreDetail>.Echec(isbn.Erreur!);
        }

        if (await _uow.Livres.TrouverParIsbnAsync(isbn.Valeur!.Valeur, ct) is not null)
        {
            return Resultat<LivreDetail>.Echec(ErreurMetier.IsbnDejaUtilise);
        }

        if (!await _uow.Auteurs.ExisteAsync(dto.AuteurId, ct))
        {
            return Resultat<LivreDetail>.Echec(ErreurMetier.AuteurIntrouvable);
        }

        if (!await _uow.Categories.ExisteAsync(dto.CategorieId, ct))
        {
            return Resultat<LivreDetail>.Echec(ErreurMetier.CategorieIntrouvable);
        }

        var livre = new Livre(
            0,
            dto.Titre.Trim(),
            isbn.Valeur,
            dto.Resume?.Trim(),
            dto.AnneePublication,
            dto.NombreExemplaires,
            dto.NombreExemplaires,
            dto.CouvertureUrl?.Trim(),
            dto.AuteurId,
            dto.CategorieId);

        await _uow.Livres.AjouterAsync(livre, ct);
        await _uow.EnregistrerAsync(ct);
        MetriquesMetier.LivreCree();

        return await ObtenirAsync(livre.Id, ct);
    }

    public async Task<Resultat<bool>> ModifierAsync(
        int id,
        LivreModifier dto,
        CancellationToken ct = default)
    {
        var livre = await _uow.Livres.TrouverParIdAsync(id, ct);
        if (livre is null)
        {
            return Resultat<bool>.Echec(ErreurMetier.LivreIntrouvable);
        }

        // R6 + ADR 0009 : le stock disponible se dérive des emprunts en cours.
        var empruntsEnCours = await _uow.Emprunts.CompterEnCoursParLivreAsync(id, ct);
        var nombreDisponibles = dto.NombreExemplaires - empruntsEnCours;
        if (nombreDisponibles < 0)
        {
            return Resultat<bool>.Echec(ErreurMetier.StockIncoherent);
        }

        var isbn = Isbn.Creer(dto.Isbn);
        if (!isbn.EstSucces)
        {
            return Resultat<bool>.Echec(isbn.Erreur!);
        }

        if (!string.Equals(isbn.Valeur!.Valeur, livre.Isbn.Valeur, StringComparison.Ordinal)
            && await _uow.Livres.TrouverParIsbnAsync(isbn.Valeur.Valeur, ct) is not null)
        {
            return Resultat<bool>.Echec(ErreurMetier.IsbnDejaUtilise);
        }

        if (!await _uow.Auteurs.ExisteAsync(dto.AuteurId, ct))
        {
            return Resultat<bool>.Echec(ErreurMetier.AuteurIntrouvable);
        }

        if (!await _uow.Categories.ExisteAsync(dto.CategorieId, ct))
        {
            return Resultat<bool>.Echec(ErreurMetier.CategorieIntrouvable);
        }

        var miseAJour = livre.MettreAjour(
            dto.Titre.Trim(),
            isbn.Valeur,
            dto.Resume?.Trim(),
            dto.AnneePublication,
            dto.NombreExemplaires,
            nombreDisponibles,
            dto.CouvertureUrl?.Trim(),
            dto.AuteurId,
            dto.CategorieId);

        if (!miseAJour.EstSucces)
        {
            return Resultat<bool>.Echec(miseAJour.Erreur!);
        }

        await _uow.EnregistrerAsync(ct);
        return Resultat<bool>.Succes(true);
    }

    public async Task<Resultat<bool>> SupprimerAsync(int id, CancellationToken ct = default)
    {
        var livre = await _uow.Livres.TrouverParIdAsync(id, ct);
        if (livre is null)
        {
            return Resultat<bool>.Echec(ErreurMetier.LivreIntrouvable);
        }

        if (await _uow.Emprunts.CompterParLivreAsync(livre.Id, ct) > 0)
        {
            return Resultat<bool>.Echec(ErreurMetier.LivreLie);
        }

        _uow.Livres.Supprimer(livre);
        await _uow.EnregistrerAsync(ct);
        return Resultat<bool>.Succes(true);
    }

    private static bool TryNormaliserTri(string? tri, string? sens, out string triNormalise, out bool descendant)
    {
        triNormalise = (tri ?? "titre").Trim().ToLowerInvariant();
        descendant = string.Equals(sens?.Trim(), "desc", StringComparison.OrdinalIgnoreCase);

        if (sens is not null
            && !string.Equals(sens.Trim(), "asc", StringComparison.OrdinalIgnoreCase)
            && !descendant)
        {
            return false;
        }

        return triNormalise is "titre" or "auteur" or "annee" or "disponibilites";
    }
}
