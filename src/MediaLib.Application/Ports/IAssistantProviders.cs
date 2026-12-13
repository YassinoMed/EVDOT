namespace MediaLib.Application.Ports;

/// <summary>Usage prévu d'un embedding : indexation (document) ou recherche (requête).</summary>
public enum EmbeddingUsage
{
    Document = 0,
    Requete = 1,
}

/// <summary>Fournisseur de vecteurs d'embedding (Gemini). Aucune donnée personnelle n'y transite.</summary>
public interface IEmbeddingProvider
{
    /// <summary>Génère un vecteur par texte, dans l'ordre d'entrée. Lève AssistantProviderException en cas d'échec.</summary>
    Task<IReadOnlyList<float[]>> GenererAsync(
        IReadOnlyList<string> textes,
        EmbeddingUsage usage,
        CancellationToken ct = default);
}

/// <summary>Message de conversation pour un fournisseur de génération.</summary>
public sealed record ChatMessage(string Role, string Contenu);

/// <summary>Requête de complétion : le prompt système est toujours en première position.</summary>
public sealed record ChatCompletionRequest(
    IReadOnlyList<ChatMessage> Messages,
    double Temperature,
    int JetonsMax);

/// <summary>Réponse de complétion normalisée entre fournisseurs.</summary>
public sealed record ChatCompletionResponse(
    string Contenu,
    string Fournisseur,
    string Modele,
    int? JetonsEntree,
    int? JetonsSortie);

/// <summary>Fournisseur de génération de texte (Gemini primaire, NVIDIA de secours).</summary>
public interface IChatCompletionProvider
{
    /// <summary>Génère une réponse. Lève AssistantProviderException en cas d'échec du fournisseur.</summary>
    Task<ChatCompletionResponse> CompleterAsync(ChatCompletionRequest requete, CancellationToken ct = default);
}
