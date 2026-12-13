namespace MediaLib.Application.Observabilite;

using System.Diagnostics.Metrics;

/// <summary>
/// Métriques métier OTel (ML3-T03, Phase 2 — observabilité). Compteurs d'événements
/// métier avec des dimensions non sensibles uniquement (décision de modération,
/// statut) : jamais de contenu, d'identifiant utilisateur ni de donnée personnelle
/// (ML3-004). Le meter « MediaLib.Metier » doit être enregistré via
/// <c>AddMeter(MetriquesMetier.MeterName)</c> dans l'API pour l'export OTLP.
/// </summary>
public static class MetriquesMetier
{
    public const string MeterName = "MediaLib.Metier";

    private static readonly Meter Meter = new(MeterName, "1.0.0");

    // État lu par les tests unitaires (valeurs agrégées, non sensibles).
    internal static long LivresCreesValeur;
    internal static long EmpruntsCreesValeur;
    internal static long EmpruntsRetournesValeur;
    internal static long EmpruntsProlongesValeur;
    internal static long ReservationsCreeesValeur;
    internal static long ReservationsAnnuleesValeur;
    internal static long AmendesPayeesValeur;
    internal static long AmendesAnnuleesValeur;
    internal static long FavorisAjoutesValeur;
    internal static long AvisPubliesValeur;
    internal static long AvisModeresValeur;
    internal static string? AvisModerationDecision;

    /// <summary>Livres créés dans le catalogue.</summary>
    public static readonly Counter<long> LivresCrees =
        Meter.CreateCounter<long>("medialib.metier.livres.crees", unit: "{livre}",
            description: "Livres créés dans le catalogue.");

    /// <summary>Emprunts créés.</summary>
    public static readonly Counter<long> EmpruntsCrees =
        Meter.CreateCounter<long>("medialib.metier.emprunts.crees", unit: "{emprunt}",
            description: "Emprunts créés.");

    /// <summary>Retours d'emprunt effectués.</summary>
    public static readonly Counter<long> EmpruntsRetournes =
        Meter.CreateCounter<long>("medialib.metier.emprunts.retours", unit: "{retour}",
            description: "Retours d'emprunt effectués.");

    /// <summary>Prolongations d'emprunt accordées.</summary>
    public static readonly Counter<long> EmpruntsProlonges =
        Meter.CreateCounter<long>("medialib.metier.emprunts.prolongations", unit: "{prolongation}",
            description: "Prolongations d'emprunt accordées.");

    /// <summary>Réservations créées.</summary>
    public static readonly Counter<long> ReservationsCreees =
        Meter.CreateCounter<long>("medialib.metier.reservations.creees", unit: "{reservation}",
            description: "Réservations créées.");

    /// <summary>Réservations annulées.</summary>
    public static readonly Counter<long> ReservationsAnnulees =
        Meter.CreateCounter<long>("medialib.metier.reservations.annulees", unit: "{reservation}",
            description: "Réservations annulées.");

    /// <summary>Amendes payées.</summary>
    public static readonly Counter<long> AmendesPayees =
        Meter.CreateCounter<long>("medialib.metier.amendes.payees", unit: "{amende}",
            description: "Amendes payées.");

    /// <summary>Amendes annulées (staff).</summary>
    public static readonly Counter<long> AmendesAnnulees =
        Meter.CreateCounter<long>("medialib.metier.amendes.annulees", unit: "{amende}",
            description: "Amendes annulées.");

    /// <summary>Favoris ajoutés.</summary>
    public static readonly Counter<long> FavorisAjoutes =
        Meter.CreateCounter<long>("medialib.metier.favoris.ajoutes", unit: "{favori}",
            description: "Favoris ajoutés.");

    /// <summary>Avis publiés.</summary>
    public static readonly Counter<long> AvisPublies =
        Meter.CreateCounter<long>("medialib.metier.avis.publies", unit: "{avis}",
            description: "Avis publiés.");

    /// <summary>Avis modérés (tag decision = approuve|refuse).</summary>
    public static readonly Counter<long> AvisModeres =
        Meter.CreateCounter<long>("medialib.metier.avis.moderes", unit: "{avis}",
            description: "Avis modérés (tag decision).");

    // --- Points d'ancrage phases 3-4 (ML3-T03) ---

    /// <summary>Listes de recommandations générées.</summary>
    public static readonly Counter<long> RecommandationsGenerees =
        Meter.CreateCounter<long>("medialib.metier.recommandations.generees", unit: "{lot}",
            description: "Listes de recommandations générées.");

    /// <summary>Latence de génération d'une liste de recommandations, en secondes.</summary>
    public static readonly Histogram<double> RecommandationGenerationDuration =
        Meter.CreateHistogram<double>("medialib.metier.recommandation.generation.duration", unit: "s",
            description: "Latence de génération des recommandations.");

    /// <summary>Exécutions de workflow (tag statut = succes|echec|annule).</summary>
    public static readonly Counter<long> WorkflowsExecutions =
        Meter.CreateCounter<long>("medialib.metier.workflows.executions", unit: "{execution}",
            description: "Exécutions de workflow (tag statut).");

    /// <summary>Latence d'exécution d'un workflow, en secondes.</summary>
    public static readonly Histogram<double> WorkflowExecutionDuration =
        Meter.CreateHistogram<double>("medialib.metier.workflow.execution.duration", unit: "s",
            description: "Latence d'exécution des workflows.");

    public static void LivreCree()
    {
        LivresCreesValeur++;
        LivresCrees.Add(1);
    }

    public static void EmpruntCree()
    {
        EmpruntsCreesValeur++;
        EmpruntsCrees.Add(1);
    }

    public static void EmpruntRetourne()
    {
        EmpruntsRetournesValeur++;
        EmpruntsRetournes.Add(1);
    }

    public static void EmpruntProlonge()
    {
        EmpruntsProlongesValeur++;
        EmpruntsProlonges.Add(1);
    }

    public static void ReservationCreee()
    {
        ReservationsCreeesValeur++;
        ReservationsCreees.Add(1);
    }

    public static void ReservationAnnulee()
    {
        ReservationsAnnuleesValeur++;
        ReservationsAnnulees.Add(1);
    }

    public static void AmendePayee()
    {
        AmendesPayeesValeur++;
        AmendesPayees.Add(1);
    }

    public static void AmendeAnnulee()
    {
        AmendesAnnuleesValeur++;
        AmendesAnnulees.Add(1);
    }

    public static void FavoriAjoute()
    {
        FavorisAjoutesValeur++;
        FavorisAjoutes.Add(1);
    }

    public static void AvisPublie()
    {
        AvisPubliesValeur++;
        AvisPublies.Add(1);
    }

    /// <summary>Enregistre une modération d'avis. <paramref name="decision"/> ∈ {approuve, refuse}.</summary>
    public static void AvisModere(string decision)
    {
        AvisModeresValeur++;
        AvisModerationDecision = decision;
        AvisModeres.Add(1, new KeyValuePair<string, object?>("decision", decision));
    }
}
