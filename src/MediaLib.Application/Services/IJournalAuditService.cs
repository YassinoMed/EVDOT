namespace MediaLib.Application.Services;

using MediaLib.Domain;
using MediaLib.Shared.Dto;

public interface IJournalAuditService
{
    Task<Resultat<PagedResult<JournalAuditDto>>> RechercherAsync(
        JournalAuditFiltre filtre,
        CancellationToken ct = default);
}
