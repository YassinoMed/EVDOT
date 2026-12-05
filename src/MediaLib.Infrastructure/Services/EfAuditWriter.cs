namespace MediaLib.Infrastructure.Services;

using MediaLib.Application.Ports;
using MediaLib.Domain.Entities;
using MediaLib.Infrastructure.Data;

/// <summary>Écriture immédiate d'une trace d'audit (indépendante des transactions métier).</summary>
public sealed class EfAuditWriter : IAuditWriter
{
    private readonly AppDbContext _db;
    private readonly IClock _clock;

    public EfAuditWriter(AppDbContext db, IClock clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task EnregistrerAsync(
        string? utilisateurId,
        string action,
        string entite,
        string? entiteId,
        string? details,
        string? adresseIp,
        CancellationToken ct = default)
    {
        var entree = new JournalAudit(
            0,
            string.IsNullOrWhiteSpace(utilisateurId) ? null : utilisateurId,
            action,
            entite,
            entiteId,
            string.IsNullOrWhiteSpace(details) ? null : details[..Math.Min(details.Length, 1000)],
            _clock.UtcNow,
            adresseIp);

        _db.JournalAudit.Add(entree);
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
    }
}
