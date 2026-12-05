namespace MediaLib.Application.Ports;

using MediaLib.Shared.Dto;

/// <summary>Création et consultation des sauvegardes de la base.</summary>
public interface ISauvegardeStore
{
    Task<SauvegardeDto> CreerAsync(CancellationToken ct = default);
    Task<IReadOnlyList<SauvegardeDto>> ListerAsync(CancellationToken ct = default);
}
