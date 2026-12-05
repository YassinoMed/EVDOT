namespace MediaLib.Application.Ports;

using MediaLib.Domain.Entities;
using MediaLib.Shared.Dto;

public interface IJournalAuditRepository
{
    Task AjouterAsync(JournalAudit entree, CancellationToken ct = default);
    Task<(List<JournalAudit> Items, int Total)> RechercherAsync(
        JournalAuditFiltre filtre,
        CancellationToken ct = default);
}

/// <summary>Écriture d'une trace d'audit depuis les couches API/infrastructure.</summary>
public interface IAuditWriter
{
    Task EnregistrerAsync(
        string? utilisateurId,
        string action,
        string entite,
        string? entiteId,
        string? details,
        string? adresseIp,
        CancellationToken ct = default);
}
