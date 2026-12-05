namespace MediaLib.Application.Services;

using MediaLib.Domain;
using MediaLib.Shared.Dto;

/// <summary>Import et export CSV du catalogue (personnel).</summary>
public interface IImportExportService
{
    Task<byte[]> ExporterCatalogueAsync(CancellationToken ct = default);

    Task<Resultat<ImportResultatDto>> ImporterCatalogueAsync(Stream contenu, CancellationToken ct = default);
}
