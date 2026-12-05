namespace MediaLib.Application.Services;

using System.Globalization;
using MediaLib.Application.Ports;
using MediaLib.Domain.Entities;
using MediaLib.Shared.Dto;

public sealed class StatistiquesService : IStatistiquesService
{
    private const int MoisAffiches = 12;

    private readonly IUnitOfWork _uow;
    private readonly IUtilisateurRepository _utilisateurs;
    private readonly IClock _clock;

    public StatistiquesService(IUnitOfWork uow, IUtilisateurRepository utilisateurs, IClock clock)
    {
        _uow = uow;
        _utilisateurs = utilisateurs;
        _clock = clock;
    }

    public async Task<StatistiquesMembreDto> StatistiquesMembreAsync(
        string utilisateurId,
        CancellationToken ct = default)
    {
        var maintenant = _clock.UtcNow;
        var emprunts = await _uow.Emprunts.ParUtilisateurAsync(utilisateurId, ct).ConfigureAwait(false);
        var amendes = await _uow.Amendes.ParUtilisateurAsync(utilisateurId, ct).ConfigureAwait(false);
        var reservations = await _uow.Reservations
            .ParUtilisateurAsync(utilisateurId, ct)
            .ConfigureAwait(false);
        var favoris = await _uow.Favoris.CompterParUtilisateurAsync(utilisateurId, ct).ConfigureAwait(false);
        var avis = await _uow.Avis.ParUtilisateurAsync(utilisateurId, ct).ConfigureAwait(false);

        var livreIds = emprunts.Select(emprunt => emprunt.LivreId).Distinct().ToList();
        var livres = (await _uow.Livres.ListeAsync(ct).ConfigureAwait(false))
            .Where(livre => livreIds.Contains(livre.Id))
            .ToList();
        var livreParId = livres.ToDictionary(livre => livre.Id);

        return new StatistiquesMembreDto(
            emprunts.Count,
            emprunts.Count(emprunt => emprunt.DateRetourEffective is null),
            emprunts.Count(emprunt => emprunt.EnRetard(maintenant)),
            emprunts.Count(emprunt => emprunt.DateRetourEffective is not null),
            reservations.Count(reservation => reservation.EstActive),
            favoris,
            avis.Count(avisItem => avisItem.Statut == StatutAvis.Approuve),
            amendes.Where(amende => amende.Statut == StatutAmende.Impayee).Sum(amende => amende.Montant),
            await LibelleLePlusFrequentAsync(
                    emprunts, livreParId, livre => livre.CategorieId,
                    id => _uow.Categories.TrouverParIdAsync(id, ct),
                    categorie => categorie.Libelle).ConfigureAwait(false),
            await LibelleLePlusFrequentAsync(
                    emprunts, livreParId, livre => livre.AuteurId,
                    id => _uow.Auteurs.TrouverParIdAsync(id, ct),
                    auteur => auteur.NomComplet).ConfigureAwait(false),
            ConstruireActiviteMensuelle(emprunts, maintenant));
    }

    public async Task<TableauBordDto> TableauBordAsync(CancellationToken ct = default)
    {
        var maintenant = _clock.UtcNow;
        var livres = await _uow.Livres.ListeAsync(ct).ConfigureAwait(false);
        var emprunts = await _uow.Emprunts.ListeAsync(ct).ConfigureAwait(false);
        var reservations = await _uow.Reservations.ListeAsync(ct).ConfigureAwait(false);
        var amendes = await _uow.Amendes.ListeAsync(ct).ConfigureAwait(false);
        var membres = await _utilisateurs.CompterAsync(ct).ConfigureAwait(false);
        var avisEnAttente = await _uow.Avis.CompterEnAttenteAsync(ct).ConfigureAwait(false);

        var livreParId = livres.ToDictionary(livre => livre.Id);
        var topLivres = emprunts
            .GroupBy(emprunt => emprunt.LivreId)
            .Select(groupe => new { LivreId = groupe.Key, Emprunts = groupe.Count() })
            .OrderByDescending(item => item.Emprunts)
            .ThenBy(item => item.LivreId)
            .Take(5)
            .Select(item => new LivrePopulaireDto(
                item.LivreId,
                livreParId.GetValueOrDefault(item.LivreId)?.Titre ?? string.Empty,
                item.Emprunts))
            .ToList();

        return new TableauBordDto(
            livres.Count,
            livres.Sum(livre => livre.NombreExemplaires),
            livres.Sum(livre => livre.NombreDisponibles),
            emprunts.Count(emprunt => emprunt.DateRetourEffective is null),
            emprunts.Count(emprunt => emprunt.EnRetard(maintenant)),
            reservations.Count(reservation => reservation.Statut == StatutReservation.EnAttente),
            avisEnAttente,
            membres,
            amendes.Where(amende => amende.Statut == StatutAmende.Impayee).Sum(amende => amende.Montant),
            topLivres,
            ConstruireActiviteMensuelle(emprunts, maintenant));
    }

    private static List<PointMensuelDto> ConstruireActiviteMensuelle(
        IReadOnlyCollection<Emprunt> emprunts,
        DateTimeOffset maintenant)
    {
        var points = new List<PointMensuelDto>(MoisAffiches);
        for (var decalage = MoisAffiches - 1; decalage >= 0; decalage--)
        {
            var mois = maintenant.AddMonths(-decalage);
            var cle = mois.ToString("yyyy-MM", CultureInfo.InvariantCulture);
            points.Add(new PointMensuelDto(
                cle,
                emprunts.Count(emprunt =>
                    emprunt.DateEmprunt.ToString("yyyy-MM", CultureInfo.InvariantCulture) == cle)));
        }

        return points;
    }

    private static async Task<string?> LibelleLePlusFrequentAsync<T>(
        IReadOnlyCollection<Emprunt> emprunts,
        IReadOnlyDictionary<int, Livre> livreParId,
        Func<Livre, int> clef,
        Func<int, Task<T?>> chargeur,
        Func<T, string> libelle)
        where T : class
    {
        var compteurs = new Dictionary<int, int>();
        foreach (var emprunt in emprunts)
        {
            var livre = livreParId.GetValueOrDefault(emprunt.LivreId);
            if (livre is not null)
            {
                var cle = clef(livre);
                compteurs[cle] = compteurs.GetValueOrDefault(cle) + 1;
            }
        }

        var meilleur = compteurs
            .OrderByDescending(pair => pair.Value)
            .ThenBy(pair => pair.Key)
            .FirstOrDefault();
        if (meilleur.Value == 0)
        {
            return null;
        }

        var entite = await chargeur(meilleur.Key).ConfigureAwait(false);
        return entite is null ? null : libelle(entite);
    }
}
