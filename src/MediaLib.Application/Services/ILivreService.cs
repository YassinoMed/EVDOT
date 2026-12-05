namespace MediaLib.Application.Services;

using MediaLib.Domain;
using MediaLib.Shared.Dto;

public interface ILivreService
{
    Task<Resultat<PagedResult<LivreResume>>> RechercherAsync(LivreFiltre filtre, CancellationToken ct = default);
    Task<Resultat<LivreDetail>> ObtenirAsync(int id, CancellationToken ct = default);
    Task<Resultat<LivreDetail>> CreerAsync(LivreCreer dto, CancellationToken ct = default);
    Task<Resultat<bool>> ModifierAsync(int id, LivreModifier dto, CancellationToken ct = default);
    Task<Resultat<bool>> SupprimerAsync(int id, CancellationToken ct = default);
}
