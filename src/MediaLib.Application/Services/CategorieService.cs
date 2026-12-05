namespace MediaLib.Application.Services;

using MediaLib.Application.Ports;
using MediaLib.Domain;
using MediaLib.Domain.Entities;
using MediaLib.Shared.Dto;

public sealed class CategorieService : ICategorieService
{
    private readonly IUnitOfWork _uow;

    public CategorieService(IUnitOfWork uow) => _uow = uow;

    public async Task<List<CategorieDto>> ListerAsync(CancellationToken ct = default)
    {
        var categories = await _uow.Categories.ListeAsync(ct).ConfigureAwait(false);
        return categories
            .OrderBy(categorie => categorie.Libelle, StringComparer.OrdinalIgnoreCase)
            .Select(categorie => new CategorieDto(categorie.Id, categorie.Libelle))
            .ToList();
    }

    public async Task<Resultat<CategorieDto>> ObtenirAsync(int id, CancellationToken ct = default)
    {
        var categorie = await _uow.Categories.TrouverParIdAsync(id, ct).ConfigureAwait(false);
        return categorie is null
            ? Resultat<CategorieDto>.Echec(ErreurMetier.CategorieIntrouvable)
            : Resultat<CategorieDto>.Succes(new CategorieDto(categorie.Id, categorie.Libelle));
    }

    public async Task<Resultat<CategorieDto>> CreerAsync(CategorieCreer dto, CancellationToken ct = default)
    {
        var categorie = new Categorie(0, dto.Libelle.Trim());
        await _uow.Categories.AjouterAsync(categorie, ct).ConfigureAwait(false);
        await _uow.EnregistrerAsync(ct).ConfigureAwait(false);
        return Resultat<CategorieDto>.Succes(new CategorieDto(categorie.Id, categorie.Libelle));
    }

    public async Task<Resultat<bool>> ModifierAsync(
        int id,
        CategorieCreer dto,
        CancellationToken ct = default)
    {
        var categorie = await _uow.Categories.TrouverParIdAsync(id, ct).ConfigureAwait(false);
        if (categorie is null)
        {
            return Resultat<bool>.Echec(ErreurMetier.CategorieIntrouvable);
        }

        categorie.MettreAjour(dto.Libelle.Trim());
        await _uow.EnregistrerAsync(ct).ConfigureAwait(false);
        return Resultat<bool>.Succes(true);
    }

    public async Task<Resultat<bool>> SupprimerAsync(int id, CancellationToken ct = default)
    {
        var categorie = await _uow.Categories.TrouverParIdAsync(id, ct).ConfigureAwait(false);
        if (categorie is null)
        {
            return Resultat<bool>.Echec(ErreurMetier.CategorieIntrouvable);
        }

        if (await _uow.Categories.CompterLivresAsync(id, ct).ConfigureAwait(false) > 0)
        {
            return Resultat<bool>.Echec(ErreurMetier.ElementLie);
        }

        _uow.Categories.Supprimer(categorie);
        await _uow.EnregistrerAsync(ct).ConfigureAwait(false);
        return Resultat<bool>.Succes(true);
    }
}
