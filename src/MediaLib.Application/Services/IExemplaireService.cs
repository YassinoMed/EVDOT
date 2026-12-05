namespace MediaLib.Application.Services;

using MediaLib.Domain;
using MediaLib.Shared.Dto;

public interface IExemplaireService
{
    Task<Resultat<List<ExemplaireDto>>> ParLivreAsync(int livreId, CancellationToken ct = default);

    Task<Resultat<ExemplaireDto>> CreerAsync(int livreId, ExemplaireCreer dto, CancellationToken ct = default);

    Task<Resultat<ExemplaireDto>> ModifierAsync(
        int livreId,
        int id,
        ExemplaireModifier dto,
        CancellationToken ct = default);

    Task<Resultat<bool>> SupprimerAsync(int livreId, int id, CancellationToken ct = default);
}
