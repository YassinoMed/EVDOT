namespace MediaLib.Application.Services;

using MediaLib.Application.Ports;
using MediaLib.Domain;
using MediaLib.Shared.Dto;

/// <summary>Administration de l'assistant : métriques agrégées, signalements, réindexation.</summary>
public interface IAdminAssistantService
{
    Task<AssistantAdminStats> StatistiquesAsync(CancellationToken ct = default);

    Task<Resultat<PagedResult<AssistantSignalementDto>>> SignalementsAsync(
        string? statut,
        int page,
        int taille,
        CancellationToken ct = default);

    Task<Resultat<bool>> TraiterSignalementAsync(
        string adminId,
        Guid id,
        TraiterSignalementRequest demande,
        CancellationToken ct = default);

    /// <summary>Lève AssistantProviderException si le fournisseur d'embedding est indisponible.</summary>
    Task<Resultat<AssistantReindexResultat>> ReindexerAsync(CancellationToken ct = default);
}
