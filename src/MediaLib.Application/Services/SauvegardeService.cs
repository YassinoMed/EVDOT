namespace MediaLib.Application.Services;

using MediaLib.Application.Ports;
using MediaLib.Domain;
using MediaLib.Shared.Dto;

public sealed class SauvegardeService : ISauvegardeService
{
    private readonly ISauvegardeStore _store;

    public SauvegardeService(ISauvegardeStore store) => _store = store;

    public async Task<Resultat<SauvegardeDto>> CreerAsync(CancellationToken ct = default)
    {
        try
        {
            return Resultat<SauvegardeDto>.Succes(
                await _store.CreerAsync(ct).ConfigureAwait(false));
        }
        catch (IOException)
        {
            return Resultat<SauvegardeDto>.Echec(ErreursMetier.SauvegardeImpossible);
        }
        catch (InvalidOperationException)
        {
            return Resultat<SauvegardeDto>.Echec(ErreursMetier.SauvegardeImpossible);
        }
    }

    public async Task<IReadOnlyList<SauvegardeDto>> ListerAsync(CancellationToken ct = default) =>
        await _store.ListerAsync(ct).ConfigureAwait(false);
}
