namespace MediaLib.Application.Services;

using MediaLib.Domain;
using MediaLib.Shared.Dto;

public interface IAuteurService
{
    Task<List<AuteurDto>> ListerAsync(CancellationToken ct = default);
    Task<Resultat<AuteurDto>> ObtenirAsync(int id, CancellationToken ct = default);
    Task<Resultat<AuteurDto>> CreerAsync(AuteurCreer dto, CancellationToken ct = default);
    Task<Resultat<bool>> ModifierAsync(int id, AuteurCreer dto, CancellationToken ct = default);
    Task<Resultat<bool>> SupprimerAsync(int id, CancellationToken ct = default);
}
