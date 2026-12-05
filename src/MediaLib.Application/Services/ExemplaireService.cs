namespace MediaLib.Application.Services;

using MediaLib.Application.Ports;
using MediaLib.Domain;
using MediaLib.Domain.Entities;
using MediaLib.Shared.Dto;

public sealed class ExemplaireService : IExemplaireService
{
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;

    public ExemplaireService(IUnitOfWork uow, IClock clock)
    {
        _uow = uow;
        _clock = clock;
    }

    public async Task<Resultat<List<ExemplaireDto>>> ParLivreAsync(
        int livreId,
        CancellationToken ct = default)
    {
        if (await _uow.Livres.TrouverParIdAsync(livreId, ct).ConfigureAwait(false) is null)
        {
            return Resultat<List<ExemplaireDto>>.Echec(ErreurMetier.LivreIntrouvable);
        }

        var exemplaires = await _uow.Exemplaires.ParLivreAsync(livreId, ct).ConfigureAwait(false);
        return Resultat<List<ExemplaireDto>>.Succes(
            exemplaires.OrderBy(exemplaire => exemplaire.CodeBarres, StringComparer.Ordinal)
                .Select(Mapper)
                .ToList());
    }

    public async Task<Resultat<ExemplaireDto>> CreerAsync(
        int livreId,
        ExemplaireCreer dto,
        CancellationToken ct = default)
    {
        var livre = await _uow.Livres.TrouverParIdAsync(livreId, ct).ConfigureAwait(false);
        if (livre is null)
        {
            return Resultat<ExemplaireDto>.Echec(ErreurMetier.LivreIntrouvable);
        }

        if (await _uow.Exemplaires
                .TrouverParCodeBarresAsync(dto.CodeBarres.Trim(), ct)
                .ConfigureAwait(false)
            is not null)
        {
            return Resultat<ExemplaireDto>.Echec(ErreursMetier.ExemplaireCodeDuplique);
        }

        var creation = Exemplaire.Creer(
            livreId,
            dto.CodeBarres,
            dto.Emplacement,
            _clock.UtcNow);
        if (!creation.EstSucces)
        {
            return Resultat<ExemplaireDto>.Echec(creation.Erreur!);
        }

        var exemplaire = creation.Valeur!;
        await _uow.Exemplaires.AjouterAsync(exemplaire, ct).ConfigureAwait(false);
        livre.AjouterExemplaire();
        await _uow.EnregistrerAsync(ct).ConfigureAwait(false);
        return Resultat<ExemplaireDto>.Succes(Mapper(exemplaire));
    }

    public async Task<Resultat<ExemplaireDto>> ModifierAsync(
        int livreId,
        int id,
        ExemplaireModifier dto,
        CancellationToken ct = default)
    {
        var exemplaire = await _uow.Exemplaires.TrouverParIdAsync(id, ct).ConfigureAwait(false);
        if (exemplaire is null || exemplaire.LivreId != livreId)
        {
            return Resultat<ExemplaireDto>.Echec(ErreursMetier.ExemplaireIntrouvable);
        }

        if (dto.Emplacement is not null)
        {
            exemplaire.Deplacer(dto.Emplacement);
        }

        if (!string.IsNullOrWhiteSpace(dto.Etat)
            && !Enum.TryParse<EtatExemplaire>(dto.Etat, ignoreCase: true, out _))
        {
            return Resultat<ExemplaireDto>.Echec(ErreursMetier.ExemplaireEtatInvalide);
        }

        if (Enum.TryParse<EtatExemplaire>(dto.Etat, ignoreCase: true, out var nouvelEtat)
            && nouvelEtat != exemplaire.Etat)
        {
            var transition = await AppliquerTransitionAsync(exemplaire, nouvelEtat, ct).ConfigureAwait(false);
            if (!transition.EstSucces)
            {
                return Resultat<ExemplaireDto>.Echec(transition.Erreur!);
            }
        }

        await _uow.EnregistrerAsync(ct).ConfigureAwait(false);
        return Resultat<ExemplaireDto>.Succes(Mapper(exemplaire));
    }

    public async Task<Resultat<bool>> SupprimerAsync(
        int livreId,
        int id,
        CancellationToken ct = default)
    {
        var exemplaire = await _uow.Exemplaires.TrouverParIdAsync(id, ct).ConfigureAwait(false);
        if (exemplaire is null || exemplaire.LivreId != livreId)
        {
            return Resultat<bool>.Echec(ErreursMetier.ExemplaireIntrouvable);
        }

        if (exemplaire.Etat == EtatExemplaire.Emprunte)
        {
            return Resultat<bool>.Echec(ErreursMetier.ExemplaireEmprunte);
        }

        var livre = await _uow.Livres.TrouverParIdAsync(livreId, ct).ConfigureAwait(false);
        if (livre is null)
        {
            return Resultat<bool>.Echec(ErreurMetier.LivreIntrouvable);
        }

        var retraitStock = exemplaire.Etat is EtatExemplaire.Disponible or EtatExemplaire.Reserve
            ? livre.RetirerExemplaire()
            : livre.RetirerExemplaireEmprunte();
        if (!retraitStock.EstSucces)
        {
            return Resultat<bool>.Echec(retraitStock.Erreur!);
        }

        _uow.Exemplaires.Supprimer(exemplaire);
        await _uow.EnregistrerAsync(ct).ConfigureAwait(false);
        return Resultat<bool>.Succes(true);
    }

    private async Task<Resultat> AppliquerTransitionAsync(
        Exemplaire exemplaire,
        EtatExemplaire nouvelEtat,
        CancellationToken ct)
    {
        var ancienEtat = exemplaire.Etat;
        var livre = await _uow.Livres.TrouverParIdAsync(exemplaire.LivreId, ct).ConfigureAwait(false);
        if (livre is null)
        {
            return ErreurMetier.LivreIntrouvable;
        }

        Resultat transition = nouvelEtat switch
        {
            EtatExemplaire.Disponible => exemplaire.RemettreEnService(),
            EtatExemplaire.Reserve => exemplaire.Reserver(),
            EtatExemplaire.Perdu => exemplaire.DeclarerPerdu(),
            EtatExemplaire.Retire => exemplaire.Retirer(),
            _ => exemplaire.Emprunter(),
        };

        if (!transition.EstSucces)
        {
            return transition;
        }

        // Ajustement du stock agrégé pour rester cohérent avec l'inventaire.
        if (nouvelEtat is EtatExemplaire.Perdu or EtatExemplaire.Retire)
        {
            return ancienEtat is EtatExemplaire.Emprunte or EtatExemplaire.Perdu or EtatExemplaire.Retire
                ? livre.RetirerExemplaireEmprunte()
                : livre.RetirerExemplaire();
        }

        if (ancienEtat is EtatExemplaire.Perdu or EtatExemplaire.Retire
            && nouvelEtat is EtatExemplaire.Disponible or EtatExemplaire.Reserve)
        {
            livre.AjouterExemplaire();
        }

        return Resultat.Succes();
    }

    private static ExemplaireDto Mapper(Exemplaire exemplaire) =>
        new(
            exemplaire.Id,
            exemplaire.LivreId,
            exemplaire.CodeBarres,
            exemplaire.Etat.ToString(),
            exemplaire.Emplacement,
            exemplaire.DateAcquisition);
}
