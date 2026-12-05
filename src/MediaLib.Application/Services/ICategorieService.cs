namespace MediaLib.Application.Services;

using MediaLib.Domain;
using MediaLib.Shared.Dto;

public interface ICategorieService
{
    Task<List<CategorieDto>> ListerAsync(CancellationToken ct = default);
    Task<Resultat<CategorieDto>> ObtenirAsync(int id, CancellationToken ct = default);
    Task<Resultat<CategorieDto>> CreerAsync(CategorieCreer dto, CancellationToken ct = default);
    Task<Resultat<bool>> ModifierAsync(int id, CategorieCreer dto, CancellationToken ct = default);
    Task<Resultat<bool>> SupprimerAsync(int id, CancellationToken ct = default);
}
