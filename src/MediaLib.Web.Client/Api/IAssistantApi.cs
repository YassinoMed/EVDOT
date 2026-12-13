namespace MediaLib.Web.Client.Api;

using MediaLib.Shared.Dto;

public interface IAssistantApi
{
    Task<AssistantReponse> PoserQuestionAsync(string message, Guid? conversationId, CancellationToken cancellationToken = default);

    Task<PagedResult<AssistantConversationResume>> MesConversationsAsync(
        int page = 1,
        int taille = 20,
        CancellationToken cancellationToken = default);

    Task<AssistantConversationDetail> ObtenirConversationAsync(Guid id, CancellationToken cancellationToken = default);

    Task SupprimerConversationAsync(Guid id, CancellationToken cancellationToken = default);

    Task SignalerAsync(Guid messageId, string motif, CancellationToken cancellationToken = default);

    Task<AssistantAdminStats> StatistiquesAdminAsync(CancellationToken cancellationToken = default);

    Task<PagedResult<AssistantSignalementDto>> SignalementsAsync(
        string? statut,
        int page,
        int taille,
        CancellationToken cancellationToken = default);

    Task TraiterSignalementAsync(Guid id, string decision, string? commentaire, CancellationToken cancellationToken = default);

    Task<AssistantReindexResultatDto> ReindexerAsync(CancellationToken cancellationToken = default);
}

public sealed class AssistantApi(IBffTransport transport) : BffApiClient(transport), IAssistantApi
{
    public async Task<AssistantReponse> PoserQuestionAsync(
        string message,
        Guid? conversationId,
        CancellationToken cancellationToken = default)
    {
        var demande = new AssistantQuestion { Message = message, ConversationId = conversationId };
        return await SendJsonAsync<AssistantReponse, AssistantQuestion>(
            HttpMethod.Post,
            "/api/assistant/messages",
            demande,
            cancellationToken);
    }

    public Task<PagedResult<AssistantConversationResume>> MesConversationsAsync(
        int page = 1,
        int taille = 20,
        CancellationToken cancellationToken = default) =>
        GetAsync<PagedResult<AssistantConversationResume>>(
            $"/api/assistant/conversations?page={page}&taille={taille}",
            cancellationToken);

    public Task<AssistantConversationDetail> ObtenirConversationAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        GetAsync<AssistantConversationDetail>($"/api/assistant/conversations/{id}", cancellationToken);

    public Task SupprimerConversationAsync(Guid id, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Delete, $"/api/assistant/conversations/{id}", cancellationToken);

    public async Task SignalerAsync(
        Guid messageId,
        string motif,
        CancellationToken cancellationToken = default)
    {
        var demande = new SignalementAssistantRequest { Motif = motif };
        await SendJsonAsync<SignalementAssistantRequest>(
            HttpMethod.Post,
            $"/api/assistant/messages/{messageId}/signaler",
            demande,
            cancellationToken);
    }

    public Task<AssistantAdminStats> StatistiquesAdminAsync(CancellationToken cancellationToken = default) =>
        GetAsync<AssistantAdminStats>("/api/admin/assistant/statistiques", cancellationToken);

    public Task<PagedResult<AssistantSignalementDto>> SignalementsAsync(
        string? statut,
        int page,
        int taille,
        CancellationToken cancellationToken = default)
    {
        var statutPartie = string.IsNullOrWhiteSpace(statut) ? string.Empty : $"&statut={statut}";
        return GetAsync<PagedResult<AssistantSignalementDto>>(
            $"/api/admin/assistant/signalements?page={page}&taille={taille}{statutPartie}",
            cancellationToken);
    }

    public async Task TraiterSignalementAsync(
        Guid id,
        string decision,
        string? commentaire,
        CancellationToken cancellationToken = default)
    {
        var demande = new TraiterSignalementRequest { Decision = decision, Commentaire = commentaire };
        await SendJsonAsync<TraiterSignalementRequest>(
            HttpMethod.Post,
            $"/api/admin/assistant/signalements/{id}/traiter",
            demande,
            cancellationToken);
    }

    public Task<AssistantReindexResultatDto> ReindexerAsync(CancellationToken cancellationToken = default) =>
        SendJsonAsync<AssistantReindexResultatDto, object>(
            HttpMethod.Post,
            "/api/admin/assistant/reindex",
            new { },
            cancellationToken);
}
