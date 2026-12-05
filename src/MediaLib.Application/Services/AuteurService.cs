namespace MediaLib.Application.Services;

using MediaLib.Application.Ports;
using MediaLib.Domain;
using MediaLib.Domain.Entities;
using MediaLib.Shared.Dto;

public sealed class AuteurService : IAuteurService
{
    private readonly IUnitOfWork _uow;

    public AuteurService(IUnitOfWork uow) => _uow = uow;

    public async Task<List<AuteurDto>> ListerAsync(CancellationToken ct = default)
    {
        var auteurs = await _uow.Auteurs.ListeAsync(ct).ConfigureAwait(false);
        return auteurs
            .OrderBy(auteur => auteur.Nom, StringComparer.OrdinalIgnoreCase)
            .ThenBy(auteur => auteur.Prenom, StringComparer.OrdinalIgnoreCase)
            .Select(Mapper)
            .ToList();
    }

    public async Task<Resultat<AuteurDto>> ObtenirAsync(int id, CancellationToken ct = default)
    {
        var auteur = await _uow.Auteurs.TrouverParIdAsync(id, ct).ConfigureAwait(false);
        return auteur is null
            ? Resultat<AuteurDto>.Echec(ErreurMetier.AuteurIntrouvable)
            : Resultat<AuteurDto>.Succes(Mapper(auteur));
    }

    public async Task<Resultat<AuteurDto>> CreerAsync(AuteurCreer dto, CancellationToken ct = default)
    {
        var auteur = new Auteur(0, dto.Nom.Trim(), dto.Prenom.Trim(), dto.Biographie?.Trim());
        await _uow.Auteurs.AjouterAsync(auteur, ct).ConfigureAwait(false);
        await _uow.EnregistrerAsync(ct).ConfigureAwait(false);
        return Resultat<AuteurDto>.Succes(Mapper(auteur));
    }

    public async Task<Resultat<bool>> ModifierAsync(
        int id,
        AuteurCreer dto,
        CancellationToken ct = default)
    {
        var auteur = await _uow.Auteurs.TrouverParIdAsync(id, ct).ConfigureAwait(false);
        if (auteur is null)
        {
            return Resultat<bool>.Echec(ErreurMetier.AuteurIntrouvable);
        }

        auteur.MettreAjour(dto.Nom.Trim(), dto.Prenom.Trim(), dto.Biographie?.Trim());
        await _uow.EnregistrerAsync(ct).ConfigureAwait(false);
        return Resultat<bool>.Succes(true);
    }

    public async Task<Resultat<bool>> SupprimerAsync(int id, CancellationToken ct = default)
    {
        var auteur = await _uow.Auteurs.TrouverParIdAsync(id, ct).ConfigureAwait(false);
        if (auteur is null)
        {
            return Resultat<bool>.Echec(ErreurMetier.AuteurIntrouvable);
        }

        if (await _uow.Auteurs.CompterLivresAsync(id, ct).ConfigureAwait(false) > 0)
        {
            return Resultat<bool>.Echec(ErreurMetier.ElementLie);
        }

        _uow.Auteurs.Supprimer(auteur);
        await _uow.EnregistrerAsync(ct).ConfigureAwait(false);
        return Resultat<bool>.Succes(true);
    }

    private static AuteurDto Mapper(Auteur auteur) =>
        new(auteur.Id, auteur.Nom, auteur.Prenom, auteur.Biographie, auteur.NomComplet);
}
