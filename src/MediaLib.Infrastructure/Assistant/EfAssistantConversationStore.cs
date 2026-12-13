namespace MediaLib.Infrastructure.Assistant;

using MediaLib.Application.Ports;
using MediaLib.Domain.Entities;
using MediaLib.Infrastructure.Data;
using MediaLib.Shared.Dto;
using Microsoft.EntityFrameworkCore;

public sealed class EfAssistantConversationStore(AppDbContext db) : IAssistantConversationStore
{
    public Task<AssistantConversation?> TrouverConversationAsync(Guid id, CancellationToken ct = default) =>
        db.AssistantConversations.FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task AjouterConversationAsync(AssistantConversation conversation, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(conversation);
        db.AssistantConversations.Add(conversation);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    public async Task SupprimerConversationAsync(AssistantConversation conversation, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(conversation);
        db.AssistantConversations.Remove(conversation);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    public Task<AssistantMessage?> TrouverMessageAsync(Guid id, CancellationToken ct = default) =>
        db.AssistantMessages.FirstOrDefaultAsync(m => m.Id == id, ct);

    public async Task<IReadOnlyList<AssistantMessage>> MessagesAsync(Guid conversationId, int limite, CancellationToken ct = default)
    {
        // SQLite ne supporte pas ORDER BY sur DateTimeOffset : tri mémoire (volume borné).
        var messages = await db.AssistantMessages
            .AsNoTracking()
            .Where(m => m.ConversationId == conversationId)
            .ToListAsync(ct)
            .ConfigureAwait(false);
        var tries = messages
            .OrderBy(m => m.CreeLe)
            .ThenBy(m => m.Id)
            .ToList();
        return tries.Count <= limite ? tries : tries.Skip(tries.Count - limite).ToList();
    }

    public async Task<IReadOnlyList<AssistantCitation>> CitationsAsync(IReadOnlyList<Guid> messageIds, CancellationToken ct = default)
    {
        if (messageIds.Count == 0)
        {
            return [];
        }

        return await db.AssistantCitations
            .AsNoTracking()
            .Where(c => messageIds.Contains(c.MessageId))
            .OrderBy(c => c.Id)
            .ToListAsync(ct)
            .ConfigureAwait(false);
    }

    public async Task AjouterMessageAsync(AssistantMessage message, IReadOnlyList<AssistantCitation> citations, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(message);
        ArgumentNullException.ThrowIfNull(citations);
        db.AssistantMessages.Add(message);
        if (citations.Count > 0)
        {
            db.AssistantCitations.AddRange(citations);
        }

        await db.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    public Task EnregistrerAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);

    public Task<int> CompterConversationsAsync(string utilisateurId, CancellationToken ct = default) =>
        db.AssistantConversations.CountAsync(c => c.UtilisateurId == utilisateurId, ct);

    public async Task<int> CompterMessagesUtilisateurAsync(
        string utilisateurId,
        DateTimeOffset depuis,
        CancellationToken ct = default)
    {
        var conversationIds = await db.AssistantConversations
            .Where(c => c.UtilisateurId == utilisateurId)
            .Select(c => c.Id)
            .ToListAsync(ct)
            .ConfigureAwait(false);
        if (conversationIds.Count == 0)
        {
            return 0;
        }

        // SQLite ne traduit pas les prédicats DateTimeOffset : projection légère puis comptage mémoire.
        var messages = await db.AssistantMessages
            .AsNoTracking()
            .Where(m => conversationIds.Contains(m.ConversationId))
            .Select(m => new { m.Role, m.CreeLe })
            .ToListAsync(ct)
            .ConfigureAwait(false);
        return messages.Count(l => l.Role == RoleAssistantMessage.Utilisateur && l.CreeLe >= depuis);
    }

    public async Task<PagedResult<AssistantConversationResume>> ConversationsAsync(
        string utilisateurId,
        int page,
        int taille,
        CancellationToken ct = default)
    {
        var requete = db.AssistantConversations
            .AsNoTracking()
            .Where(c => c.UtilisateurId == utilisateurId);

        if (!db.Database.IsSqlite())
        {
            var total = await requete.CountAsync(ct).ConfigureAwait(false);
            var conversations = await requete
                .OrderByDescending(c => c.MisAJourLe)
                .ThenByDescending(c => c.Id)
                .Skip((page - 1) * taille)
                .Take(taille)
                .Select(c => new { c.Id, c.Titre, c.MisAJourLe })
                .ToListAsync(ct)
                .ConfigureAwait(false);
            var compteurs = await CompteursAsync(conversations.Select(c => c.Id).ToList(), ct).ConfigureAwait(false);
            var items = conversations
                .Select(c => new AssistantConversationResume(c.Id, c.Titre, c.MisAJourLe, compteurs.GetValueOrDefault(c.Id)))
                .ToList();
            return new PagedResult<AssistantConversationResume>(items, page, taille, total);
        }

        // SQLite : ORDER BY DateTimeOffset non supporté ; le volume est borné par
        // AssistantOptions.MaxConversations (50 par utilisateur), tri et pagination en mémoire.
        var toutes = await requete.ToListAsync(ct).ConfigureAwait(false);
        var triees = toutes
            .OrderByDescending(c => c.MisAJourLe)
            .ThenByDescending(c => c.Id)
            .ToList();
        var pageItems = triees
            .Skip((page - 1) * taille)
            .Take(taille)
            .ToList();
        var compteursSqlite = await CompteursAsync(pageItems.Select(c => c.Id).ToList(), ct).ConfigureAwait(false);
        var resumes = pageItems
            .Select(c => new AssistantConversationResume(c.Id, c.Titre, c.MisAJourLe, compteursSqlite.GetValueOrDefault(c.Id)))
            .ToList();
        return new PagedResult<AssistantConversationResume>(resumes, page, taille, triees.Count);
    }

    private async Task<Dictionary<Guid, int>> CompteursAsync(List<Guid> ids, CancellationToken ct)
    {
        if (ids.Count == 0)
        {
            return [];
        }

        return await db.AssistantMessages
            .Where(m => ids.Contains(m.ConversationId))
            .GroupBy(m => m.ConversationId)
            .Select(g => new { ConversationId = g.Key, Total = g.Count() })
            .ToDictionaryAsync(x => x.ConversationId, x => x.Total, ct)
            .ConfigureAwait(false);
    }
}
