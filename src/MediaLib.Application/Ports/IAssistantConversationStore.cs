namespace MediaLib.Application.Ports;

using MediaLib.Domain.Entities;
using MediaLib.Shared.Dto;

/// <summary>Persistance des conversations et messages de l'assistant.</summary>
public interface IAssistantConversationStore
{
    Task<AssistantConversation?> TrouverConversationAsync(Guid id, CancellationToken ct = default);

    Task AjouterConversationAsync(AssistantConversation conversation, CancellationToken ct = default);

    /// <summary>Supprime la conversation, ses messages et citations (cascade).</summary>
    Task SupprimerConversationAsync(AssistantConversation conversation, CancellationToken ct = default);

    Task<AssistantMessage?> TrouverMessageAsync(Guid id, CancellationToken ct = default);

    /// <summary>Messages d'une conversation, du plus ancien au plus récent.</summary>
    Task<IReadOnlyList<AssistantMessage>> MessagesAsync(Guid conversationId, int limite, CancellationToken ct = default);

    Task<IReadOnlyList<AssistantCitation>> CitationsAsync(IReadOnlyList<Guid> messageIds, CancellationToken ct = default);

    Task AjouterMessageAsync(AssistantMessage message, IReadOnlyList<AssistantCitation> citations, CancellationToken ct = default);

    Task EnregistrerAsync(CancellationToken ct = default);

    Task<int> CompterConversationsAsync(string utilisateurId, CancellationToken ct = default);

    /// <summary>Messages utilisateur envoyés depuis la date donnée (quota journalier).</summary>
    Task<int> CompterMessagesUtilisateurAsync(string utilisateurId, DateTimeOffset depuis, CancellationToken ct = default);

    Task<PagedResult<AssistantConversationResume>> ConversationsAsync(
        string utilisateurId,
        int page,
        int taille,
        CancellationToken ct = default);
}
