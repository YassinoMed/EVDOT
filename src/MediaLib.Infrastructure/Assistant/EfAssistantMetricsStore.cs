namespace MediaLib.Infrastructure.Assistant;

using MediaLib.Application.Ports;
using MediaLib.Domain.Entities;
using MediaLib.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

public sealed class EfAssistantMetricsStore(AppDbContext db) : IAssistantMetricsStore
{
    public Task<int> CompterConversationsAsync(CancellationToken ct = default) =>
        db.AssistantConversations.CountAsync(ct);

    public async Task<int> CompterMessagesAsync(DateTimeOffset? depuis = null, CancellationToken ct = default)
    {
        if (depuis is null)
        {
            return await db.AssistantMessages.CountAsync(ct).ConfigureAwait(false);
        }

        // SQLite ne traduit pas les prédicats DateTimeOffset : projection légère puis comptage mémoire.
        var dates = await db.AssistantMessages
            .AsNoTracking()
            .Select(m => m.CreeLe)
            .ToListAsync(ct)
            .ConfigureAwait(false);
        return dates.Count(d => d >= depuis);
    }

    public async Task<int> CompterUtilisateursActifsAsync(DateTimeOffset depuis, CancellationToken ct = default)
    {
        var lignes = await db.AssistantConversations
            .AsNoTracking()
            .Select(c => new { c.UtilisateurId, c.MisAJourLe })
            .ToListAsync(ct)
            .ConfigureAwait(false);
        return lignes
            .Where(l => l.MisAJourLe >= depuis)
            .Select(l => l.UtilisateurId)
            .Distinct()
            .Count();
    }

    public async Task<IReadOnlyList<(string Fournisseur, int Messages, int? JetonsEntree, int? JetonsSortie)>> UsageParFournisseurAsync(
        DateTimeOffset depuis,
        CancellationToken ct = default)
    {
        // Volume total borné par le quota journalier : projection légère et filtrage
        // entièrement en mémoire (SQLite ne traduit ni ORDER BY ni certains prédicats
        // DateTimeOffset/enum selon la forme de la requête).
        var lignes = await db.AssistantMessages
            .AsNoTracking()
            .Select(m => new { m.Role, m.Fournisseur, m.CreeLe, m.JetonsEntree, m.JetonsSortie })
            .ToListAsync(ct)
            .ConfigureAwait(false);

        return lignes
            .Where(l => l.CreeLe >= depuis
                && l.Role == RoleAssistantMessage.Assistant
                && l.Fournisseur is not null)
            .GroupBy(l => l.Fournisseur!)
            .Select(g => (g.Key, g.Count(), g.Sum(l => l.JetonsEntree), g.Sum(l => l.JetonsSortie)))
            .ToList();
    }
}
