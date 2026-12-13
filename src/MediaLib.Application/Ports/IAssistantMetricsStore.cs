namespace MediaLib.Application.Ports;

/// <summary>Indicateurs agrégés de l'assistant (aucun contenu de conversation).</summary>
public interface IAssistantMetricsStore
{
    Task<int> CompterConversationsAsync(CancellationToken ct = default);

    Task<int> CompterMessagesAsync(DateTimeOffset? depuis = null, CancellationToken ct = default);

    Task<int> CompterUtilisateursActifsAsync(DateTimeOffset depuis, CancellationToken ct = default);

    /// <summary>Volume de réponses par fournisseur depuis la date donnée.</summary>
    Task<IReadOnlyList<(string Fournisseur, int Messages, int? JetonsEntree, int? JetonsSortie)>> UsageParFournisseurAsync(
        DateTimeOffset depuis,
        CancellationToken ct = default);
}
