namespace MediaLib.Application.Ports;

/// <summary>Résultat d'une réindexation de l'index assistant.</summary>
public sealed record AssistantReindexResultat(
    int Documents,
    int ChunksMisAJour,
    int ChunksSupprimes,
    TimeSpan Duree);

/// <summary>Réindexation de l'index public de l'assistant (catalogue). Réservée aux administrateurs.</summary>
public interface IAssistantIndexer
{
    /// <summary>Lève AssistantProviderException si le fournisseur d'embedding est indisponible.</summary>
    Task<AssistantReindexResultat> ReindexerAsync(CancellationToken ct = default);
}
