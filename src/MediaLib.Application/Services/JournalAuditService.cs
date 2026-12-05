namespace MediaLib.Application.Services;

using MediaLib.Application.Ports;
using MediaLib.Domain;
using MediaLib.Domain.Entities;
using MediaLib.Shared.Dto;

public sealed class JournalAuditService : IJournalAuditService
{
    private readonly IUnitOfWork _uow;

    public JournalAuditService(IUnitOfWork uow) => _uow = uow;

    public async Task<Resultat<PagedResult<JournalAuditDto>>> RechercherAsync(
        JournalAuditFiltre filtre,
        CancellationToken ct = default)
    {
        if (filtre.Page < 1 || filtre.Taille is < 1 or > 200)
        {
            return Resultat<PagedResult<JournalAuditDto>>.Echec(ErreurMetier.ParametreInvalide);
        }

        if (filtre.Du is { } du && filtre.Au is { } au && du > au)
        {
            return Resultat<PagedResult<JournalAuditDto>>.Echec(ErreurMetier.ParametreInvalide);
        }

        var (items, total) = await _uow.JournalAudit
            .RechercherAsync(filtre, ct)
            .ConfigureAwait(false);

        return Resultat<PagedResult<JournalAuditDto>>.Succes(
            new PagedResult<JournalAuditDto>(
                items.Select(Mapper).ToList(),
                filtre.Page,
                filtre.Taille,
                total));
    }

    private static JournalAuditDto Mapper(JournalAudit entree) =>
        new(
            entree.Id,
            entree.UtilisateurId,
            entree.Action,
            entree.Entite,
            entree.EntiteId,
            entree.Details,
            entree.Date,
            entree.AdresseIp);
}
