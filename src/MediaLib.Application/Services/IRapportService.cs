namespace MediaLib.Application.Services;

/// <summary>Génération de rapports PDF (personnel).</summary>
public interface IRapportService
{
    Task<byte[]> EmpruntsPdfAsync(bool uniquementEnRetard, CancellationToken ct = default);

    Task<byte[]> AmendesPdfAsync(CancellationToken ct = default);
}
