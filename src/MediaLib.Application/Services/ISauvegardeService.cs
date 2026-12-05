namespace MediaLib.Application.Services;

using MediaLib.Domain;
using MediaLib.Shared.Dto;

public interface ISauvegardeService
{
    Task<Resultat<SauvegardeDto>> CreerAsync(CancellationToken ct = default);

    Task<IReadOnlyList<SauvegardeDto>> ListerAsync(CancellationToken ct = default);
}
