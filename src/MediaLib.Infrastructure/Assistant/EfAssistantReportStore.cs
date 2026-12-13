namespace MediaLib.Infrastructure.Assistant;

using MediaLib.Application.Ports;
using MediaLib.Domain.Entities;
using MediaLib.Infrastructure.Data;
using MediaLib.Shared.Dto;
using Microsoft.EntityFrameworkCore;

public sealed class EfAssistantReportStore(AppDbContext db) : IAssistantReportStore
{
    public async Task AjouterAsync(AssistantReport signalement, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(signalement);
        db.AssistantReports.Add(signalement);
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    public Task<AssistantReport?> TrouverAsync(Guid id, CancellationToken ct = default) =>
        db.AssistantReports.FirstOrDefaultAsync(r => r.Id == id, ct);

    public Task EnregistrerAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);

    public async Task<PagedResult<AssistantSignalementDto>> ListerAsync(
        string? statut,
        int page,
        int taille,
        CancellationToken ct = default)
    {
        var requete = db.AssistantReports.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(statut))
        {
            var statutEnum = statut switch
            {
                "ouvert" => StatutSignalementAssistant.Ouvert,
                "traite" => StatutSignalementAssistant.Traite,
                _ => StatutSignalementAssistant.Rejete,
            };
            requete = requete.Where(r => r.Statut == statutEnum);
        }

        var total = await requete.CountAsync(ct).ConfigureAwait(false);
        if (db.Database.IsSqlite())
        {
            // SQLite : ORDER BY DateTimeOffset non supporté ; tri et pagination en mémoire.
            var tous = await requete.ToListAsync(ct).ConfigureAwait(false);
            var tries = tous
                .OrderByDescending(r => r.CreeLe)
                .ThenByDescending(r => r.Id)
                .Skip((page - 1) * taille)
                .Take(taille);
            return new PagedResult<AssistantSignalementDto>(
                tries.Select(VersDto).ToList(),
                page,
                taille,
                total);
        }

        var items = await requete
            .OrderByDescending(r => r.CreeLe)
            .ThenByDescending(r => r.Id)
            .Skip((page - 1) * taille)
            .Take(taille)
            .ToListAsync(ct)
            .ConfigureAwait(false);
        return new PagedResult<AssistantSignalementDto>(
            items.Select(VersDto).ToList(),
            page,
            taille,
            total);
    }

    private static AssistantSignalementDto VersDto(AssistantReport r) => new(
        r.Id,
        r.ConversationId,
        r.MessageId,
        r.UtilisateurId,
        r.Motif,
        r.Statut == StatutSignalementAssistant.Ouvert
            ? "ouvert"
            : r.Statut == StatutSignalementAssistant.Traite ? "traite" : "rejete",
        r.CreeLe,
        r.TraiteLe,
        r.TraitePar,
        r.Decision);

    public Task<int> CompterOuvertsAsync(CancellationToken ct = default) =>
        db.AssistantReports.CountAsync(r => r.Statut == StatutSignalementAssistant.Ouvert, ct);
}
