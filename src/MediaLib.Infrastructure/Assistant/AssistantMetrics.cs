namespace MediaLib.Infrastructure.Assistant;

using System.Diagnostics.Metrics;
using System.Runtime.CompilerServices;

/// <summary>
/// Métriques OTel de l'assistant (ML3-T02). Instruments cumulatifs avec dimensions
/// non sensibles (fournisseur, usage) — jamais de contenu de prompt ni de données
/// personnelles (ML3-004).
/// </summary>
public sealed class AssistantMetrics
{
    public const string SourceName = "MediaLib.Assistant";

    private static readonly Meter Meter = new(SourceName, "1.0.0");

    /// <summary>État lu par les tests d'intégration (dimensions non sensibles uniquement).</summary>
    internal static long GenerationsValeur;
    internal static string? GenerationsFournisseur;
    internal static double LatenceGenerationValeur;
    internal static string? LatenceGenerationFournisseur;
    internal static long SecoursValeur;
    internal static string? SecoursPrimaire;
    internal static long EmbeddingsValeur;
    internal static string? EmbeddingsUsage;
    internal static double LatenceEmbeddingValeur;
    internal static string? LatenceEmbeddingUsage;

    /// <summary>Nombre de vecteurs d'embedding produits (tag usage).</summary>
    public static readonly Counter<long> EmbeddingsProduits =
        Meter.CreateCounter<long>(
            "medialib.assistant.embeddings",
            unit: "{vecteur}",
            description: "Vecteurs d'embedding produits par fournisseur.");

    /// <summary>Réponses de génération produites (tag fournisseur).</summary>
    public static readonly Counter<long> Generations =
        Meter.CreateCounter<long>(
            "medialib.assistant.generations",
            unit: "{réponse}",
            description: "Réponses de génération produites.");

    /// <summary>Bascules vers le fournisseur de secours (tag primaire).</summary>
    public static readonly Counter<long> Secours =
        Meter.CreateCounter<long>(
            "medialib.assistant.fallback",
            unit: "{bascule}",
            description: "Bascules vers le fournisseur de secours.");

    /// <summary>Latence des appels de génération, en secondes (tag fournisseur).</summary>
    public static readonly Histogram<double> LatenceGeneration =
        Meter.CreateHistogram<double>(
            "medialib.assistant.generation.duration",
            unit: "s",
            description: "Latence des appels de génération.");

    /// <summary>Latence des lots d'embedding, en secondes (tag usage).</summary>
    public static readonly Histogram<double> LatenceEmbedding =
        Meter.CreateHistogram<double>(
            "medialib.assistant.embedding.duration",
            unit: "s",
            description: "Latence des lots d'embedding.");

    public static void EnregistrerEmbeddings(int quantite, string usage, double dureeSecondes)
    {
        EmbeddingsValeur = quantite;
        EmbeddingsUsage = usage;
        LatenceEmbeddingValeur = dureeSecondes;
        LatenceEmbeddingUsage = usage;
        EmbeddingsProduits.Add(quantite, new[] { new KeyValuePair<string, object?>("usage", usage) });
        LatenceEmbedding.Record(dureeSecondes, new[] { new KeyValuePair<string, object?>("usage", usage) });
    }

    public static void EnregistrerGeneration(string fournisseur, double dureeSecondes)
    {
        GenerationsValeur = 1;
        GenerationsFournisseur = fournisseur;
        LatenceGenerationValeur = dureeSecondes;
        LatenceGenerationFournisseur = fournisseur;
        Generations.Add(1, new[] { new KeyValuePair<string, object?>("fournisseur", fournisseur) });
        LatenceGeneration.Record(dureeSecondes, new[] { new KeyValuePair<string, object?>("fournisseur", fournisseur) });
    }

    public static void EnregistrerSecours(string primaire)
    {
        SecoursValeur = 1;
        SecoursPrimaire = primaire;
        Secours.Add(1, new[] { new KeyValuePair<string, object?>("primaire", primaire) });
    }
}
