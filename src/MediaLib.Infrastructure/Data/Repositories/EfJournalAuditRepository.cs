namespace MediaLib.Infrastructure.Data.Repositories;

using MediaLib.Application.Ports;
using MediaLib.Domain.Entities;
using MediaLib.Shared.Dto;
using Microsoft.EntityFrameworkCore;

public sealed class EfJournalAuditRepository : IJournalAuditRepository
{
    private readonly AppDbContext _db;

    public EfJournalAuditRepository(AppDbContext db) => _db = db;

    public Task AjouterAsync(JournalAudit entree, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(entree);
        _db.JournalAudit.Add(entree);
        return Task.CompletedTask;
    }

    public async Task<(List<JournalAudit> Items, int Total)> RechercherAsync(
        JournalAuditFiltre filtre,
        CancellationToken ct = default)
    {
        var requete = _db.JournalAudit.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filtre.Action))
        {
            var action = filtre.Action!.Trim();
            requete = requete.Where(entree => entree.Action.Contains(action));
        }

        if (!string.IsNullOrWhiteSpace(filtre.UtilisateurId))
        {
            var utilisateurId = filtre.UtilisateurId!.Trim();
            requete = requete.Where(entree => entree.UtilisateurId == utilisateurId);
        }

        if (filtre.Du is { } du)
        {
            requete = requete.Where(entree => entree.Date >= du);
        }

        if (filtre.Au is { } au)
        {
            requete = requete.Where(entree => entree.Date <= au);
        }

        var total = await requete.CountAsync(ct).ConfigureAwait(false);
        var items = await requete
            .OrderByDescending(entree => entree.Date)
            .ThenByDescending(entree => entree.Id)
            .Skip((filtre.Page - 1) * filtre.Taille)
            .Take(filtre.Taille)
            .ToListAsync(ct)
            .ConfigureAwait(false);

        return (items, total);
    }
}
