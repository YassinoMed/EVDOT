namespace MediaLib.Application.Assistant;

/// <summary>
/// Options de l'assistant RAG. Les clés API ne sont jamais journalisées et ne
/// sortent jamais de la configuration (User Secrets / variables d'environnement).
/// </summary>
public sealed class AssistantOptions
{
    /// <summary>Coupe-circuit global : désactivé, l'assistant répond 503.</summary>
    public bool Active { get; init; } = true;

    public string GeminiApiKey { get; init; } = string.Empty;

    public string GeminiBaseUrl { get; init; } = "https://generativelanguage.googleapis.com/v1beta";

    public string GeminiModeleEmbedding { get; init; } = "text-embedding-004";

    public string GeminiModeleChat { get; init; } = "gemini-2.0-flash";

    public string NvidiaApiKey { get; init; } = string.Empty;

    public string NvidiaBaseUrl { get; init; } = "https://integrate.api.nvidia.com/v1";

    public string NvidiaModeleChat { get; init; } = "meta/llama-3.3-70b-instruct";

    /// <summary>Modèle NIM d'embeddings (secours si Gemini est indisponible, ADR 0017).</summary>
    public string NvidiaModeleEmbedding { get; init; } = "nvidia/nemotron-3.5-embed-8b";

    /// <summary>Dimensions attendues des vecteurs d'embedding.</summary>
    public int DimensionsEmbedding { get; init; } = 768;

    /// <summary>Nombre maximum de fragments injectés dans le contexte.</summary>
    public int MaxContextChunks { get; init; } = 6;

    /// <summary>Plafond de fragments chargés en mémoire pour la recherche.</summary>
    public int MaxChunksEnMemoire { get; init; } = 2000;

    public int MaxQuestionLength { get; init; } = 2000;

    public int MaxReponseLength { get; init; } = 6000;

    /// <summary>Quota de questions utilisateur par fenêtre de 24 h.</summary>
    public int MaxMessagesParJour { get; init; } = 100;

    public int MaxConversations { get; init; } = 50;

    /// <summary>Messages de conversation réinjectés dans le prompt (borné).</summary>
    public int HistoriqueMessages { get; init; } = 6;

    public int DelaiFournisseurSecondes { get; init; } = 30;

    public double Temperature { get; init; } = 0.2;

    public int MaxJetonsSortie { get; init; } = 900;
}
