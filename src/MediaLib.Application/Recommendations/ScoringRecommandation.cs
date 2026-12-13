namespace MediaLib.Application.Recommendations;

/// <summary>Signaux normalisés d'un livre candidat à la recommandation.</summary>
public sealed record SignalLivre(
    int LivreId,
    int CategorieId,
    int AuteurId,
    int NombreDisponibles,
    double PopulariteRelative,
    float[]? Vecteur);

/// <summary>Contexte dérivé de l'historique d'un membre (ADR 0018).</summary>
public sealed record ContexteUtilisateur(
    bool DemarrageAFroid,
    IReadOnlyDictionary<int, double> AffiniteCategories,
    IReadOnlyDictionary<int, double> AffiniteAuteurs,
    IReadOnlyDictionary<int, double> CoEmprunts,
    float[]? ProfilSemantique);

/// <summary>Score détaillé d'une recommandation : composantes normalisées + explications en français.</summary>
public sealed record ScoreRecommandation(
    double ScoreTotal,
    IReadOnlyDictionary<string, double> Composantes,
    IReadOnlyList<string> Explications);

/// <summary>
/// Cœur pur du moteur hybride (ADR 0018) : chaque composante est normalisée dans
/// [0..1] et les poids disponibles sont re-normalisés — un signal manquant retire
/// son poids, il ne compte jamais comme un zéro. Aucune dépendance : testable seul.
/// </summary>
public static class ScoringRecommandation
{
    public const string ComposanteContenu = "contenu";
    public const string ComposanteCollaboratif = "collaboratif";
    public const string ComposantePopularite = "popularite";
    public const string ComposanteSemantique = "semantique";

    /// <summary>Score hybride personnalisé d'un candidat pour un membre.</summary>
    public static ScoreRecommandation CalculerPersonnalisee(
        SignalLivre candidat,
        ContexteUtilisateur contexte,
        RecommandationOptions options)
    {
        ArgumentNullException.ThrowIfNull(candidat);
        ArgumentNullException.ThrowIfNull(contexte);
        ArgumentNullException.ThrowIfNull(options);

        var composantes = new Dictionary<string, double>(StringComparer.Ordinal);
        var explications = new List<string>();

        // Popularité : toujours disponible, mais bornée même si une source externe
        // fournit une valeur non normalisée (comptage, agrégat défectueux, etc.).
        var popularite = Math.Clamp(candidat.PopulariteRelative, 0d, 1d);
        composantes[ComposantePopularite] = popularite;
        if (popularite > 0.05)
        {
            explications.Add($"Populaire dans le fonds ({popularite:P0} du pic d'emprunts).");
        }

        // Contenu : affinité catégories/auteurs de l'historique (absent en cold-start).
        if (contexte.DemarrageAFroid is false)
        {
            var categorie = Math.Clamp(contexte.AffiniteCategories.GetValueOrDefault(candidat.CategorieId), 0d, 1d);
            var auteur = Math.Clamp(contexte.AffiniteAuteurs.GetValueOrDefault(candidat.AuteurId) * 0.6, 0d, 1d);
            var contenu = Math.Max(categorie, auteur);
            if (contenu > 0)
            {
                composantes[ComposanteContenu] = contenu;
                if (contenu > 0.05)
                {
                    explications.Add("Dans la continuité de vos catégories et auteurs favoris.");
                }
            }

            // Collaboratif : co-emprunts de lecteurs au goûts proches, borné comme les autres signaux.
            var collaboratif = Math.Clamp(contexte.CoEmprunts.GetValueOrDefault(candidat.LivreId), 0d, 1d);
            if (collaboratif > 0)
            {
                composantes[ComposanteCollaboratif] = collaboratif;
                if (collaboratif > 0.05)
                {
                    explications.Add("Des lecteurs aux goûts proches ont aussi emprunté ce livre.");
                }
            }
        }

        // Sémantique : cosinus entre le profil de lecture et le vecteur du candidat.
        var semantique = CosinusSiPossible(contexte.ProfilSemantique, candidat.Vecteur);
        if (semantique is { } valeur)
        {
            composantes[ComposanteSemantique] = valeur;
            if (valeur > 0.05)
            {
                explications.Add("Semblable, par le sens, à vos lectures récentes.");
            }
        }

        return Agreger(composantes, explications, options);
    }

    /// <summary>Score de similarité d'un candidat avec un livre de référence (contenu + sémantique).</summary>
    public static ScoreRecommandation? CalculerSimilaire(
        SignalLivre candidat,
        SignalLivre reference,
        RecommandationOptions options)
    {
        ArgumentNullException.ThrowIfNull(candidat);
        ArgumentNullException.ThrowIfNull(reference);
        ArgumentNullException.ThrowIfNull(options);

        if (candidat.LivreId == reference.LivreId)
        {
            return null;
        }

        var composantes = new Dictionary<string, double>(StringComparer.Ordinal);
        var explications = new List<string>();

        if (candidat.CategorieId == reference.CategorieId)
        {
            composantes[ComposanteContenu] = 1.0;
            explications.Add("Même catégorie que le livre consulté.");
        }
        else if (candidat.AuteurId == reference.AuteurId)
        {
            composantes[ComposanteContenu] = 0.6;
            explications.Add("Du même auteur que le livre consulté.");
        }

        var semantique = CosinusSiPossible(reference.Vecteur, candidat.Vecteur);
        if (semantique is { } valeur)
        {
            composantes[ComposanteSemantique] = valeur;
            if (valeur > 0.05)
            {
                explications.Add("Proche, par le sens, du livre consulté.");
            }
        }

        if (composantes.Count == 0)
        {
            return null;
        }

        return Agreger(composantes, explications, options);
    }

    /// <summary>Re-normalisation : le score total est la moyenne pondérée des composantes disponibles.</summary>
    private static ScoreRecommandation Agreger(
        IReadOnlyDictionary<string, double> composantes,
        IReadOnlyList<string> explications,
        RecommandationOptions options)
    {
        var poids = new Dictionary<string, double>(StringComparer.Ordinal)
        {
            [ComposanteContenu] = options.PoidsContenu,
            [ComposanteCollaboratif] = options.PoidsCollaboratif,
            [ComposantePopularite] = options.PoidsPopularite,
            [ComposanteSemantique] = options.PoidsSemantique,
        };

        double sommePoidsDisponibles = 0;
        double sommePonderee = 0;
        foreach (var (nom, score) in composantes)
        {
            if (poids.TryGetValue(nom, out var w) && w > 0)
            {
                sommePoidsDisponibles += w;
                sommePonderee += w * score;
            }
        }

        var total = sommePoidsDisponibles > 0 ? sommePonderee / sommePoidsDisponibles : 0;
        return new ScoreRecommandation(Math.Clamp(total, 0d, 1d), composantes, explications);
    }

    /// <summary>Cosinus borné à [0..1] ; null si l'un des vecteurs est absent ou incompatible.</summary>
    public static double? CosinusSiPossible(float[]? a, float[]? b)
    {
        if (a is not { Length: > 0 } || b is not { Length: > 0 } || a.Length != b.Length)
        {
            return null;
        }

        double produit = 0, normeA = 0, normeB = 0;
        for (var i = 0; i < a.Length; i++)
        {
            produit += a[i] * b[i];
            normeA += a[i] * a[i];
            normeB += b[i] * b[i];
        }

        if (normeA <= double.Epsilon || normeB <= double.Epsilon)
        {
            return null;
        }

        return Math.Clamp(produit / (Math.Sqrt(normeA) * Math.Sqrt(normeB)), 0, 1);
    }
}
