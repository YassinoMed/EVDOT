namespace MediaLib.Application.Recommendations;

/// <summary>Résultat d'une évaluation de qualité sur dataset connu.</summary>
public sealed record MesureQualiteResultat(
    double PrecisionAtK,
    double NdcgAtK,
    double Coverage);

/// <summary>
/// ML3-T08b — Mesures de qualité du moteur de recommandation (ML3-008 : aucune
/// revendication de qualité sans mesure). Fonctions pures, calculées sur datasets
/// connus dans les tests. Gains binaires (livre pertinent = 1).
/// </summary>
public static class MetriquesQualiteRecommandations
{
    /// <summary>Pertinents retournés / k (0 si k = 0).</summary>
    public static double PrecisionAtK(int pertinentsDansTopK, int k)
    {
        if (k <= 0)
        {
            return 0;
        }

        return Math.Clamp((double)pertinentsDansTopK / k, 0d, 1d);
    }

    /// <summary>
    /// NDCG@k : DCG des gains réels (ordre proposé) rapporté au DCG idéal (ordre optimal),
    /// avec gain = 2^pertinent − 1 (1 pour un livre pertinent).
    /// </summary>
    public static double NdcgAtK(IReadOnlyList<int> pertinencesProposees, IReadOnlyList<int> pertinencesIdeales, int k)
    {
        ArgumentNullException.ThrowIfNull(pertinencesProposees);
        ArgumentNullException.ThrowIfNull(pertinencesIdeales);
        if (k <= 0)
        {
            return 0;
        }

        var dcg = Dcg(pertinencesProposees, k);
        var idcg = Dcg(pertinencesIdeales, k);
        return idcg <= 0 ? 0 : Math.Clamp(dcg / idcg, 0d, 1d);
    }

    /// <summary>Livres distincts recommandés / taille du catalogue (0 si catalogue vide).</summary>
    public static double Coverage(int livresDistinctsRecommandes, int tailleCatalogue)
    {
        if (tailleCatalogue <= 0)
        {
            return 0;
        }

        return Math.Clamp((double)livresDistinctsRecommandes / tailleCatalogue, 0d, 1d);
    }

    private static double Dcg(IReadOnlyList<int> pertinences, int k)
    {
        double dcg = 0;
        var rang = 1;
        foreach (var pertinent in pertinences)
        {
            if (rang > k)
            {
                break;
            }

            var gain = (1 << Math.Clamp(pertinent, 0, 10)) - 1;
            dcg += gain / Math.Log2(rang + 1);
            rang++;
        }

        return dcg;
    }
}
