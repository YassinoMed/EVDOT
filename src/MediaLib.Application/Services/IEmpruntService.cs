namespace MediaLib.Application.Services;

using MediaLib.Domain;
using MediaLib.Shared.Dto;

public interface IEmpruntService
{
    Task<Resultat<EmpruntDto>> EmprunterAsync(string utilisateurId, EmpruntCreer dto, CancellationToken ct = default);
    Task<Resultat<bool>> RetournerAsync(int empruntId, string utilisateurId, bool peutGererCatalogue, CancellationToken ct = default);
    Task<Resultat<EmpruntDto>> ProlongerAsync(int empruntId, string utilisateurId, bool peutGererCatalogue, CancellationToken ct = default);
    Task<List<EmpruntDto>> MesEmpruntsAsync(string utilisateurId, CancellationToken ct = default);
    Task<Resultat<PagedResult<EmpruntAdminDto>>> ListerAsync(bool uniquementEnRetard, int page, int taille, CancellationToken ct = default);
}
