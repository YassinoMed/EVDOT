namespace MediaLib.Application.Ports;

using MediaLib.Domain.Entities;

/// <summary>Persistance de l'index vectoriel public de l'assistant (catalogue uniquement).</summary>
public interface IAssistantIndexStore
{
    /// <summary>Fragments actifs, au maximum <paramref name="maximum"/>.</summary>
    Task<IReadOnlyList<AssistantIndexChunk>> ListerActifsAsync(int maximum, CancellationToken ct = default);

    /// <summary>Tous les fragments (réutilisation des vecteurs inchangés lors d'une réindexation).</summary>
    Task<IReadOnlyList<AssistantIndexChunk>> ListerTousAsync(CancellationToken ct = default);

    /// <summary>Remplace intégralement le contenu de l'index par les fragments fournis.</summary>
    Task RemplacerAsync(IReadOnlyList<AssistantIndexChunk> chunks, CancellationToken ct = default);

    Task MarquerEtatAsync(
        DateTimeOffset horodatage,
        int nombreChunks,
        string statut,
        string? erreur,
        CancellationToken ct = default);

    Task<(DateTimeOffset? DerniereIndexation, int NombreChunks, string? Statut)> EtatAsync(CancellationToken ct = default);
}
