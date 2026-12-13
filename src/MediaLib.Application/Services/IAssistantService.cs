namespace MediaLib.Application.Services;

using MediaLib.Domain;
using MediaLib.Shared.Dto;

/// <summary>Assistant RAG : conversations strictement privées par utilisateur.</summary>
public interface IAssistantService
{
    /// <summary>
    /// Pose une question et génère une réponse avec citations validées.
    /// Lève AssistantUnavailableException si aucun fournisseur n'est disponible.
    /// </summary>
    Task<Resultat<AssistantReponse>> DemanderAsync(
        string utilisateurId,
        bool estAdmin,
        string? adresseIp,
        AssistantQuestion question,
        CancellationToken ct = default);

    Task<Resultat<PagedResult<AssistantConversationResume>>> MesConversationsAsync(
        string utilisateurId,
        int page,
        int taille,
        CancellationToken ct = default);

    Task<Resultat<AssistantConversationDetail>> ObtenirConversationAsync(
        string utilisateurId,
        Guid id,
        CancellationToken ct = default);

    Task<Resultat<bool>> SupprimerConversationAsync(
        string utilisateurId,
        Guid id,
        CancellationToken ct = default);

    /// <summary>Signale un message de sa propre conversation (métadonnées uniquement).</summary>
    Task<Resultat<bool>> SignalerAsync(
        string utilisateurId,
        Guid messageId,
        SignalementAssistantRequest demande,
        CancellationToken ct = default);
}
