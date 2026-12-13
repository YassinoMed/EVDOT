namespace MediaLib.Infrastructure.Assistant;

using System.Globalization;
using System.Text;
using MediaLib.Application.Assistant;
using MediaLib.Application.Ports;
using MediaLib.Application.Services;

/// <summary>
/// Construit le contexte dynamique du prompt :
/// - [P1] données personnelles du demandeur UNIQUEMENT (emprunts, favoris, amendes, statistiques) ;
/// - [A1] agrégats administrateur SANS identité (tableau de bord) ;
/// - [D1] disponibilités des livres cités par la recherche RAG, lues EN DIRECT dans la base
///   via <see cref="ILivreService"/> (le stock change à chaque emprunt/retour ; l'index [S#]
///   est un instantané et ne fait pas foi pour la disponibilité).
/// Aucune donnée nominative d'un autre utilisateur n'est jamais injectée.
/// </summary>
public sealed class AssistantContextBuilder(
    IEmpruntService emprunts,
    IFavoriService favoris,
    IAmendeService amendes,
    IStatistiquesService statistiques,
    ILivreService livres) : IAssistantContextBuilder
{
    private const int EmpruntsMax = 8;
    private const int FavorisMax = 8;
    private const int AmendesMax = 5;
    private const int LivresLiveMax = 10;
    private const int SectionLongueurMax = 1200;

    public async Task<AssistantContext> ConstruireAsync(
        string utilisateurId,
        bool estAdmin,
        IReadOnlyList<int> livresMentionnes,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(utilisateurId);

        var sections = new List<AssistantContextSection>(2);

        var statistiquesMembre = await statistiques.StatistiquesMembreAsync(utilisateurId, ct).ConfigureAwait(false);
        var builder = new StringBuilder(600);
        builder.AppendLine(
            CultureInfo.InvariantCulture,
            $"Emprunts : {statistiquesMembre.EmpruntsTotal} au total, {statistiquesMembre.EmpruntsEnCours} en cours, {statistiquesMembre.EmpruntsEnRetard} en retard.");
        builder.AppendLine(
            CultureInfo.InvariantCulture,
            $"Amendes impayées : {statistiquesMembre.AmendesImpayees.ToString("F2", CultureInfo.InvariantCulture)} € ; favoris : {statistiquesMembre.Favoris} ; réservations actives : {statistiquesMembre.ReservationsActives}.");

        var mesEmprunts = await emprunts.MesEmpruntsAsync(utilisateurId, ct).ConfigureAwait(false);
        var enCours = mesEmprunts
            .Where(e => e.DateRetourEffective is null)
            .OrderBy(e => e.DateRetourPrevue)
            .Take(EmpruntsMax)
            .ToList();
        if (enCours.Count > 0)
        {
            builder.AppendLine("Emprunts en cours :");
            foreach (var emprunt in enCours)
            {
                builder.AppendLine(CultureInfo.InvariantCulture, $"- « {Nettoyer(emprunt.LivreTitre, 120)} » ({Nettoyer(emprunt.LivreAuteur, 80)}) — à rendre le {emprunt.DateRetourPrevue:yyyy-MM-dd}{(emprunt.EnRetard ? " — EN RETARD" : string.Empty)}");
            }
        }

        var mesFavoris = (await favoris.MesFavorisAsync(utilisateurId, ct).ConfigureAwait(false))
            .Take(FavorisMax)
            .ToList();
        if (mesFavoris.Count > 0)
        {
            builder.AppendLine("Favoris :");
            foreach (var favori in mesFavoris)
            {
                builder.AppendLine(CultureInfo.InvariantCulture, $"- « {Nettoyer(favori.Titre, 120)} » ({Nettoyer(favori.AuteurNomComplet, 80)}) — {favori.NombreDisponibles} disponible(s)");
            }
        }

        var mesAmendes = (await amendes.MesAmendesAsync(utilisateurId, ct).ConfigureAwait(false))
            .Where(a => !string.Equals(a.Statut, "Payee", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(a.Statut, "Annulee", StringComparison.OrdinalIgnoreCase))
            .Take(AmendesMax)
            .ToList();
        if (mesAmendes.Count > 0)
        {
            builder.AppendLine("Amendes en cours :");
            foreach (var amende in mesAmendes)
            {
                builder.AppendLine(CultureInfo.InvariantCulture, $"- « {Nettoyer(amende.LivreTitre, 120)} » — {amende.Montant.ToString("F2", CultureInfo.InvariantCulture)} € ({Nettoyer(amende.Statut, 30)})");
            }
        }

        sections.Add(new AssistantContextSection("P1", "Vos données personnelles (utilisateur authentifié)", Borne(builder.ToString())));

        if (estAdmin)
        {
            var tableau = await statistiques.TableauBordAsync(ct).ConfigureAwait(false);
            var admin = new StringBuilder(500);
            admin.AppendLine(
                CultureInfo.InvariantCulture,
                $"Catalogue : {tableau.Livres} livres, {tableau.Exemplaires} exemplaires, {tableau.Disponibles} disponibles.");
            admin.AppendLine(
                CultureInfo.InvariantCulture,
                $"Emprunts : {tableau.EmpruntsEnCours} en cours, {tableau.EmpruntsEnRetard} en retard ; réservations en attente : {tableau.ReservationsEnAttente} ; avis en attente : {tableau.AvisEnAttente}.");
            admin.AppendLine(
                CultureInfo.InvariantCulture,
                $"Membres : {tableau.Membres} ; amendes impayées : {tableau.AmendesImpayees.ToString("F2", CultureInfo.InvariantCulture)} €.");
            if (tableau.TopLivres.Count > 0)
            {
                admin.AppendLine("Livres les plus empruntés :");
                foreach (var livre in tableau.TopLivres)
                {
                    admin.AppendLine(CultureInfo.InvariantCulture, $"- « {Nettoyer(livre.Titre, 120)} » ({livre.Emprunts} emprunts)");
                }
            }

            sections.Add(new AssistantContextSection("A1", "Indicateurs administrateur (agrégats, sans identité)", Borne(admin.ToString())));
        }

        if (livresMentionnes is { Count: > 0 })
        {
            var live = new StringBuilder(400);
            var retenus = 0;
            foreach (var id in livresMentionnes.Distinct().Take(LivresLiveMax))
            {
                var resultat = await livres.ObtenirAsync(id, ct).ConfigureAwait(false);
                if (!resultat.EstSucces)
                {
                    // Livre supprimé entre la réindexation et la question : on l'ignore silencieusement.
                    continue;
                }

                var livre = resultat.Valeur!;
                live.AppendLine(
                    CultureInfo.InvariantCulture,
                    $"- « {Nettoyer(livre.Titre, 120)} » ({Nettoyer(livre.AuteurNomComplet, 80)}) — {livre.NombreDisponibles} exemplaire(s) disponible(s) sur {livre.NombreExemplaires} (lu en direct dans la base).");
                retenus++;
            }

            if (retenus > 0)
            {
                sections.Add(new AssistantContextSection(
                    "D1",
                    "Disponibilités vérifiées en direct dans la base de données",
                    Borne(live.ToString())));
            }
        }

        return new AssistantContext(sections);
    }

    private static string Nettoyer(string valeur, int longueurMax) =>
        AssistantPrompts.Extraire(valeur, longueurMax);

    private static string Borne(string contenu)
    {
        var uni = contenu.Trim();
        return uni.Length <= SectionLongueurMax ? uni : uni[..SectionLongueurMax];
    }
}
