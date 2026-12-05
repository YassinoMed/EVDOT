namespace MediaLib.Infrastructure.Services;

using MediaLib.Application.Ports;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;

/// <summary>Stockage des couvertures dans un dossier local configurable.</summary>
public sealed class DossierCouvertureStorage : ICouvertureStorage
{
    private static readonly Dictionary<string, string> TypesParExtension = new(StringComparer.Ordinal)
    {
        ["jpg"] = "image/jpeg",
        ["png"] = "image/png",
        ["webp"] = "image/webp",
    };

    private readonly string _dossier;

    public DossierCouvertureStorage(IConfiguration configuration, IWebHostEnvironment environnement)
    {
        var chemin = configuration["Stockage:CouverturePath"] ?? "covers";
        _dossier = Path.IsPathRooted(chemin)
            ? chemin
            : Path.Combine(environnement.ContentRootPath, chemin);
        Directory.CreateDirectory(_dossier);
    }

    public async Task<string> EnregistrerAsync(
        int livreId,
        Stream contenu,
        string extension,
        CancellationToken ct = default)
    {
        var nomFichier = $"livre-{livreId}.{extension}";
        var chemin = Chemin(nomFichier);
        await using var flux = File.Create(chemin);
        await contenu.CopyToAsync(flux, ct).ConfigureAwait(false);
        return $"/api/livres/{livreId}/couverture";
    }

    public Task<(Stream Contenu, string ContentType)?> LireAsync(
        int livreId,
        CancellationToken ct = default)
    {
        foreach (var extension in TypesParExtension.Keys)
        {
            var chemin = Chemin($"livre-{livreId}.{extension}");
            if (File.Exists(chemin))
            {
                return Task.FromResult<(Stream, string)?>(
                    (File.OpenRead(chemin), TypesParExtension[extension]));
            }
        }

        return Task.FromResult<(Stream, string)?>(null);
    }

    public Task SupprimerAsync(int livreId, CancellationToken ct = default)
    {
        foreach (var extension in TypesParExtension.Keys)
        {
            var chemin = Chemin($"livre-{livreId}.{extension}");
            if (File.Exists(chemin))
            {
                File.Delete(chemin);
            }
        }

        return Task.CompletedTask;
    }

    private string Chemin(string nomFichier) => Path.Combine(_dossier, nomFichier);
}
