namespace MediaLib.Application.Services;

using MediaLib.Application.Observabilite;
using MediaLib.Application.Ports;
using MediaLib.Domain;
using MediaLib.Domain.Entities;
using MediaLib.Shared.Dto;

public sealed class AmendeService : IAmendeService
{
    private readonly IUnitOfWork _uow;
    private readonly IUtilisateurRepository _utilisateurs;
    private readonly IClock _clock;

    public AmendeService(IUnitOfWork uow, IUtilisateurRepository utilisateurs, IClock clock)
    {
        _uow = uow;
        _utilisateurs = utilisateurs;
        _clock = clock;
    }

    public async Task<List<AmendeDto>> MesAmendesAsync(
        string utilisateurId,
        CancellationToken ct = default)
    {
        var amendes = await _uow.Amendes.ParUtilisateurAsync(utilisateurId, ct).ConfigureAwait(false);
        return await MapperAsync(amendes, inclureEmail: false, ct).ConfigureAwait(false);
    }

    public async Task<List<AmendeDto>> ListerAsync(CancellationToken ct = default)
    {
        var amendes = await _uow.Amendes.ListeAsync(ct).ConfigureAwait(false);
        return await MapperAsync(amendes, inclureEmail: true, ct).ConfigureAwait(false);
    }

    public async Task<Resultat<bool>> PayerAsync(
        int id,
        string utilisateurId,
        CancellationToken ct = default)
    {
        var amende = await _uow.Amendes.TrouverParIdAsync(id, ct).ConfigureAwait(false);
        if (amende is null)
        {
            return Resultat<bool>.Echec(ErreursMetier.AmendeIntrouvable);
        }

        if (amende.UtilisateurId != utilisateurId)
        {
            return Resultat<bool>.Echec(ErreursMetier.AmendeIntrouvable);
        }

        var paiement = amende.Payer(_clock.UtcNow);
        if (!paiement.EstSucces)
        {
            return Resultat<bool>.Echec(paiement.Erreur!);
        }

        await _uow.EnregistrerAsync(ct).ConfigureAwait(false);
        MetriquesMetier.AmendePayee();
        return Resultat<bool>.Succes(true);
    }

    public async Task<Resultat<bool>> AnnulerAsync(int id, CancellationToken ct = default)
    {
        var amende = await _uow.Amendes.TrouverParIdAsync(id, ct).ConfigureAwait(false);
        if (amende is null)
        {
            return Resultat<bool>.Echec(ErreursMetier.AmendeIntrouvable);
        }

        var annulation = amende.Annuler();
        if (!annulation.EstSucces)
        {
            return Resultat<bool>.Echec(annulation.Erreur!);
        }

        await _uow.EnregistrerAsync(ct).ConfigureAwait(false);
        MetriquesMetier.AmendeAnnulee();
        return Resultat<bool>.Succes(true);
    }

    private async Task<List<AmendeDto>> MapperAsync(
        IEnumerable<Amende> amendes,
        bool inclureEmail,
        CancellationToken ct)
    {
        var liste = amendes.ToList();
        if (liste.Count == 0)
        {
            return [];
        }

        var livres = await _uow.Livres.ListeAsync(ct).ConfigureAwait(false);
        var emprunts = await _uow.Emprunts.ListeAsync(ct).ConfigureAwait(false);
        var livreParId = livres.ToDictionary(livre => livre.Id);
        var empruntParId = emprunts.ToDictionary(emprunt => emprunt.Id);

        var resultat = new List<AmendeDto>(liste.Count);
        foreach (var amende in liste.OrderByDescending(item => item.DateCreation))
        {
            var livreId = empruntParId.GetValueOrDefault(amende.EmpruntId)?.LivreId ?? 0;
            var livre = livreParId.GetValueOrDefault(livreId);
            var email = string.Empty;
            if (inclureEmail)
            {
                var utilisateur = await _utilisateurs
                    .TrouverParIdAsync(amende.UtilisateurId, ct)
                    .ConfigureAwait(false);
                email = utilisateur?.Email ?? string.Empty;
            }

            resultat.Add(new AmendeDto(
                amende.Id,
                amende.EmpruntId,
                livre?.Titre ?? string.Empty,
                amende.UtilisateurId,
                email,
                amende.Montant,
                amende.Motif,
                amende.Statut.ToString(),
                amende.DateCreation,
                amende.DatePaiement));
        }

        return resultat;
    }
}
