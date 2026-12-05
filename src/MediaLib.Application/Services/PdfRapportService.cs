namespace MediaLib.Application.Services;

using System.Globalization;
using MediaLib.Application.Ports;
using MediaLib.Domain.Entities;
using MediaLib.Shared.Dto;

/// <summary>Rapports PDF du personnel : emprunts et amendes.</summary>
public sealed class PdfRapportService : IRapportService
{
    private static readonly double[] LargeurEmprunts = [220, 130, 90, 70];
    private static readonly double[] LargeurAmendes = [60, 180, 120, 80, 60];

    private readonly IUnitOfWork _uow;
    private readonly IUtilisateurRepository _utilisateurs;
    private readonly IClock _clock;

    public PdfRapportService(IUnitOfWork uow, IUtilisateurRepository utilisateurs, IClock clock)
    {
        _uow = uow;
        _utilisateurs = utilisateurs;
        _clock = clock;
    }

    public async Task<byte[]> EmpruntsPdfAsync(bool uniquementEnRetard, CancellationToken ct = default)
    {
        var maintenant = _clock.UtcNow;
        var emprunts = await _uow.Emprunts.ListeAsync(ct).ConfigureAwait(false);
        if (uniquementEnRetard)
        {
            emprunts = emprunts.Where(emprunt => emprunt.EnRetard(maintenant)).ToList();
        }

        var livres = await _uow.Livres.ListeAsync(ct).ConfigureAwait(false);
        var livreParId = livres.ToDictionary(livre => livre.Id);

        var pdf = new PdfDocumentBuilder()
            .Titre(uniquementEnRetard ? "Emprunts en retard" : "Suivi des emprunts")
            .SousTitre($"Édité le {maintenant.ToLocalTime():dd/MM/yyyy HH:mm} — MediaLib")
            .Sauter(6)
            .LigneTableau(["Livre", "Membre", "Échéance", "Statut"], LargeurEmprunts)
            .Sauter(2);

        foreach (var emprunt in emprunts.OrderByDescending(item => item.DateRetourPrevue))
        {
            var utilisateur = await _utilisateurs
                .TrouverParIdAsync(emprunt.UtilisateurId, ct)
                .ConfigureAwait(false);
            var titre = livreParId.GetValueOrDefault(emprunt.LivreId)?.Titre ?? string.Empty;
            var statut = emprunt.DateRetourEffective is not null
                ? "Rendu"
                : emprunt.EnRetard(maintenant) ? "En retard" : "En cours";

            pdf.LigneTableau(
            [
                titre,
                utilisateur?.Email ?? emprunt.UtilisateurId,
                emprunt.DateRetourPrevue.ToLocalTime().ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                statut,
            ], LargeurEmprunts);
        }

        pdf.Sauter(8).Texte($"Total : {emprunts.Count} emprunt(s).");
        return pdf.Construire();
    }

    public async Task<byte[]> AmendesPdfAsync(CancellationToken ct = default)
    {
        var amendes = await _uow.Amendes.ListeAsync(ct).ConfigureAwait(false);
        var emprunts = await _uow.Emprunts.ListeAsync(ct).ConfigureAwait(false);
        var empruntParId = emprunts.ToDictionary(emprunt => emprunt.Id);
        var livres = await _uow.Livres.ListeAsync(ct).ConfigureAwait(false);
        var livreParId = livres.ToDictionary(livre => livre.Id);

        var pdf = new PdfDocumentBuilder()
            .Titre("Amendes de retard")
            .SousTitre($"Édité le {_clock.UtcNow.ToLocalTime():dd/MM/yyyy HH:mm} — MediaLib")
            .Sauter(6)
            .LigneTableau(["N°", "Livre", "Membre", "Montant", "Statut"], LargeurAmendes)
            .Sauter(2);

        foreach (var amende in amendes.OrderByDescending(item => item.DateCreation))
        {
            var utilisateur = await _utilisateurs
                .TrouverParIdAsync(amende.UtilisateurId, ct)
                .ConfigureAwait(false);
            var livreId = empruntParId.GetValueOrDefault(amende.EmpruntId)?.LivreId ?? 0;

            pdf.LigneTableau(
            [
                amende.Id.ToString(CultureInfo.InvariantCulture),
                livreParId.GetValueOrDefault(livreId)?.Titre ?? string.Empty,
                utilisateur?.Email ?? amende.UtilisateurId,
                amende.Montant.ToString("0.00", CultureInfo.InvariantCulture) + " €",
                amende.Statut.ToString(),
            ], LargeurAmendes);
        }

        var totalImpaye = amendes
            .Where(amende => amende.Statut == StatutAmende.Impayee)
            .Sum(amende => amende.Montant);
        pdf.Sauter(8).Texte(
            $"Total impayé : {totalImpaye.ToString("0.00", CultureInfo.InvariantCulture)} € — {amendes.Count} amende(s).");
        return pdf.Construire();
    }
}
