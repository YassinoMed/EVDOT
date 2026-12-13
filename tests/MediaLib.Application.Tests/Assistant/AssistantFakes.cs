namespace MediaLib.Application.Tests.Assistant;

using System.Collections.Concurrent;
using MediaLib.Application.Assistant;
using MediaLib.Application.Exceptions;
using MediaLib.Application.Ports;
using MediaLib.Domain.Entities;
using MediaLib.Shared.Dto;

internal sealed class FakeAssistantConversations : IAssistantConversationStore
{
    public List<AssistantConversation> Conversations { get; } = [];
    public List<AssistantMessage> Messages { get; } = [];
    public List<AssistantCitation> Citations { get; } = [];

    public Task<AssistantConversation?> TrouverConversationAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(Conversations.FirstOrDefault(c => c.Id == id));

    public Task AjouterConversationAsync(AssistantConversation conversation, CancellationToken ct = default)
    {
        Conversations.Add(conversation);
        return Task.CompletedTask;
    }

    public Task SupprimerConversationAsync(AssistantConversation conversation, CancellationToken ct = default)
    {
        Conversations.RemoveAll(c => c.Id == conversation.Id);
        Messages.RemoveAll(m => m.ConversationId == conversation.Id);
        Citations.RemoveAll(c => Messages.Any(m => m.Id == c.MessageId));
        return Task.CompletedTask;
    }

    public Task<AssistantMessage?> TrouverMessageAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(Messages.FirstOrDefault(m => m.Id == id));

    public Task<IReadOnlyList<AssistantMessage>> MessagesAsync(Guid conversationId, int limite, CancellationToken ct = default)
    {
        IReadOnlyList<AssistantMessage> messages = Messages
            .Where(m => m.ConversationId == conversationId)
            .OrderBy(m => m.CreeLe)
            .ToList();
        return Task.FromResult(messages);
    }

    public Task<IReadOnlyList<AssistantCitation>> CitationsAsync(IReadOnlyList<Guid> messageIds, CancellationToken ct = default)
    {
        IReadOnlyList<AssistantCitation> citations = Citations
            .Where(c => messageIds.Contains(c.MessageId))
            .ToList();
        return Task.FromResult(citations);
    }

    public Task AjouterMessageAsync(AssistantMessage message, IReadOnlyList<AssistantCitation> citations, CancellationToken ct = default)
    {
        Messages.Add(message);
        Citations.AddRange(citations);
        return Task.CompletedTask;
    }

    public Task EnregistrerAsync(CancellationToken ct = default) => Task.CompletedTask;

    public Task<int> CompterConversationsAsync(string utilisateurId, CancellationToken ct = default) =>
        Task.FromResult(Conversations.Count(c => c.UtilisateurId == utilisateurId));

    public Task<int> CompterMessagesUtilisateurAsync(string utilisateurId, DateTimeOffset depuis, CancellationToken ct = default) =>
        Task.FromResult(0);

    public Task<PagedResult<AssistantConversationResume>> ConversationsAsync(
        string utilisateurId,
        int page,
        int taille,
        CancellationToken ct = default)
    {
        var items = Conversations
            .Where(c => c.UtilisateurId == utilisateurId)
            .OrderByDescending(c => c.MisAJourLe)
            .Select(c => new AssistantConversationResume(c.Id, c.Titre, c.MisAJourLe, Messages.Count(m => m.ConversationId == c.Id)))
            .ToList();
        return Task.FromResult(new PagedResult<AssistantConversationResume>(items, page, taille, items.Count));
    }
}

internal sealed class FakeAssistantIndex : IAssistantIndexStore
{
    public List<AssistantIndexChunk> Chunks { get; } = [];

    public Task<IReadOnlyList<AssistantIndexChunk>> ListerActifsAsync(int maximum, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<AssistantIndexChunk>>(Chunks.Where(c => c.Actif).Take(maximum).ToList());

    public Task<IReadOnlyList<AssistantIndexChunk>> ListerTousAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<AssistantIndexChunk>>([.. Chunks]);

    public Task RemplacerAsync(IReadOnlyList<AssistantIndexChunk> chunks, CancellationToken ct = default)
    {
        Chunks.Clear();
        Chunks.AddRange(chunks);
        return Task.CompletedTask;
    }

    public Task MarquerEtatAsync(DateTimeOffset horodatage, int nombreChunks, string statut, string? erreur, CancellationToken ct = default) =>
        Task.CompletedTask;

    public Task<(DateTimeOffset? DerniereIndexation, int NombreChunks, string? Statut)> EtatAsync(CancellationToken ct = default) =>
        Task.FromResult<(DateTimeOffset?, int, string?)>((null, Chunks.Count, null));
}

internal sealed class FakeAssistantContextBuilder : IAssistantContextBuilder
{
    public bool AvecSectionPersonnelle { get; set; } = true;

    public List<int> LivresMentionnes { get; } = [];

    public Task<AssistantContext> ConstruireAsync(
        string utilisateurId,
        bool estAdmin,
        IReadOnlyList<int> livresMentionnes,
        CancellationToken ct = default)
    {
        LivresMentionnes.Clear();
        LivresMentionnes.AddRange(livresMentionnes);
        var sections = new List<AssistantContextSection>();
        if (AvecSectionPersonnelle)
        {
            sections.Add(new AssistantContextSection("P1", "Vos données personnelles", $"Données de {utilisateurId}."));
        }

        if (estAdmin)
        {
            sections.Add(new AssistantContextSection("A1", "Indicateurs administrateur", "Agrégats anonymes."));
        }

        return Task.FromResult(new AssistantContext(sections));
    }
}

internal sealed class FakeEmbeddings : IEmbeddingProvider
{
    public bool Lever { get; set; }
    public List<string> Appels { get; } = [];

    public Task<IReadOnlyList<float[]>> GenererAsync(IReadOnlyList<string> textes, EmbeddingUsage usage, CancellationToken ct = default)
    {
        if (Lever)
        {
            throw new AssistantProviderException("embedding indisponible");
        }

        Appels.AddRange(textes);
        IReadOnlyList<float[]> vecteurs = textes
            .Select(t => new float[] { t.Length, usage == EmbeddingUsage.Document ? 1f : 2f, 0f, 0f })
            .ToList();
        return Task.FromResult(vecteurs);
    }
}

internal sealed class FakeChat : IChatCompletionProvider
{
    public string Reponse { get; set; } = "Voici la réponse avec la source [S1].";
    public bool Lever { get; set; }
    public List<ChatCompletionRequest> Requêtes { get; } = [];

    public Task<ChatCompletionResponse> CompleterAsync(ChatCompletionRequest requete, CancellationToken ct = default)
    {
        if (Lever)
        {
            throw new AssistantProviderException("fournisseur indisponible");
        }

        Requêtes.Add(requete);
        return Task.FromResult(new ChatCompletionResponse(Reponse, "fake", "fake-1", 100, 50));
    }
}

internal sealed class FakeAssistantReports : IAssistantReportStore
{
    public List<AssistantReport> Signalements { get; } = [];

    public Task AjouterAsync(AssistantReport signalement, CancellationToken ct = default)
    {
        Signalements.Add(signalement);
        return Task.CompletedTask;
    }

    public Task<AssistantReport?> TrouverAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(Signalements.FirstOrDefault(r => r.Id == id));

    public Task EnregistrerAsync(CancellationToken ct = default) => Task.CompletedTask;

    public Task<PagedResult<AssistantSignalementDto>> ListerAsync(string? statut, int page, int taille, CancellationToken ct = default)
    {
        var items = Signalements.Select(r => new AssistantSignalementDto(
            r.Id, r.ConversationId, r.MessageId, r.UtilisateurId, r.Motif, "ouvert", r.CreeLe, null, null, null))
            .ToList();
        return Task.FromResult(new PagedResult<AssistantSignalementDto>(items, page, taille, items.Count));
    }

    public Task<int> CompterOuvertsAsync(CancellationToken ct = default) =>
        Task.FromResult(Signalements.Count(r => r.Statut == StatutSignalementAssistant.Ouvert));
}

internal sealed class FakeAuditWriter : IAuditWriter
{
    public ConcurrentBag<(string? Utilisateur, string Action, string Entite)> Entrees { get; } = [];

    public Task EnregistrerAsync(
        string? utilisateurId,
        string action,
        string entite,
        string? entiteId,
        string? details,
        string? adresseIp,
        CancellationToken ct = default)
    {
        Entrees.Add((utilisateurId, action, entite));
        return Task.CompletedTask;
    }
}

internal static class AssistantEssai
{
    public static AssistantIndexChunk Chunk(
        Guid id,
        string titre,
        string contenu,
        string typeSource = "livre",
        string sourceId = "1",
        float[]? vecteur = null) =>
        new(id, typeSource, sourceId, titre, contenu, $"/livres/{sourceId}", Guid.NewGuid().ToString("N"), vecteur ?? [], DateTimeOffset.UtcNow);

    public static AssistantOptions Options() => new()
    {
        MaxMessagesParJour = 100,
        MaxConversations = 10,
        MaxQuestionLength = 2000,
        MaxContextChunks = 3,
        MaxChunksEnMemoire = 100,
        HistoriqueMessages = 4,
    };
}
