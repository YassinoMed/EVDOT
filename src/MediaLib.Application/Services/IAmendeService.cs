namespace MediaLib.Application.Services;

using MediaLib.Domain;
using MediaLib.Shared.Dto;

public interface IAmendeService
{
    Task<List<AmendeDto>> MesAmendesAsync(string utilisateurId, CancellationToken ct = default);

    Task<List<AmendeDto>> ListerAsync(CancellationToken ct = default);

    Task<Resultat<bool>> PayerAsync(int id, string utilisateurId, CancellationToken ct = default);

    Task<Resultat<bool>> AnnulerAsync(int id, CancellationToken ct = default);
}
