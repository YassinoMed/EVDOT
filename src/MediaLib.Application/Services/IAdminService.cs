namespace MediaLib.Application.Services;

using MediaLib.Domain;
using MediaLib.Shared.Dto;

public interface IAdminService
{
    Task<List<UtilisateurAdminDto>> ListerUtilisateursAsync(CancellationToken ct = default);
    Task<Resultat<bool>> ChangerRoleAsync(string utilisateurId, string role, CancellationToken ct = default);
    Task<Resultat<bool>> DesactiverAsync(string utilisateurId, CancellationToken ct = default);
    Task<Resultat<bool>> ReactiverAsync(string utilisateurId, CancellationToken ct = default);
    Task<Resultat<bool>> SupprimerAsync(string utilisateurId, string utilisateurIdCourant, CancellationToken ct = default);
}
