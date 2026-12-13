namespace MediaLib.Application.Tests.Fakes;

using MediaLib.Application.Ports;
using MediaLib.Shared.Dto;

/// <summary>Stock de sauvegardes en mémoire, avec échec simulable à la création.</summary>
internal sealed class FakeSauvegardeStore : ISauvegardeStore
{
    private readonly List<SauvegardeDto> _sauvegardes = [];

    public bool EchoueALaCreation { get; set; }

    public IReadOnlyList<SauvegardeDto> Sauvegardes => _sauvegardes;

    public Task<SauvegardeDto> CreerAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        if (EchoueALaCreation)
        {
            throw new IOException("Espace disque insuffisant (simulé).");
        }

        var sauvegarde = new SauvegardeDto(
            $"medialib-{_sauvegardes.Count + 1:000}.db",
            4096L * (_sauvegardes.Count + 1),
            new DateTimeOffset(2026, 12, 12, 10, 0, 0, TimeSpan.Zero).AddMinutes(_sauvegardes.Count));
        _sauvegardes.Add(sauvegarde);
        return Task.FromResult(sauvegarde);
    }

    public Task<IReadOnlyList<SauvegardeDto>> ListerAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult<IReadOnlyList<SauvegardeDto>>(_sauvegardes.ToList());
    }
}
