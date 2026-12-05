namespace MediaLib.Infrastructure.Services;

using System.Globalization;
using MediaLib.Application.Ports;
using MediaLib.Infrastructure.Data;
using MediaLib.Shared.Dto;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

/// <summary>
/// Sauvegardes de la base : VACUUM INTO pour SQLite, BACKUP DATABASE pour SQL Server.
/// Les fichiers sont horodatés dans un dossier local configurable.
/// </summary>
public sealed class SauvegardeStore : ISauvegardeStore
{
    private readonly AppDbContext _db;
    private readonly string _dossier;

    public SauvegardeStore(AppDbContext db, IConfiguration configuration, IWebHostEnvironment environnement)
    {
        _db = db;
        var chemin = configuration["Stockage:SauvegardePath"] ?? "sauvegardes";
        _dossier = Path.IsPathRooted(chemin)
            ? chemin
            : Path.Combine(environnement.ContentRootPath, chemin);
        Directory.CreateDirectory(_dossier);
    }

    public async Task<SauvegardeDto> CreerAsync(CancellationToken ct = default)
    {
        var horodatage = DateTimeOffset.UtcNow.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        var nomFichier = _db.Database.IsSqlite()
            ? $"medialib-{horodatage}.db"
            : $"medialib-{horodatage}.bak";
        var destination = Path.Combine(_dossier, nomFichier);

        if (_db.Database.IsSqlite())
        {
            // VACUUM INTO n'accepte pas de paramètre SQL : le chemin est un chemin
            // serveur contrôlé (horodaté), les apostrophes sont doublées ci-dessus.
#pragma warning disable EF1002
            var cheminNettoye = destination.Replace("'", "''", StringComparison.Ordinal);
            await _db.Database
                .ExecuteSqlRawAsync($"VACUUM INTO '{cheminNettoye}'", ct)
                .ConfigureAwait(false);
#pragma warning restore EF1002
        }
        else
        {
#pragma warning disable EF1002
            var cheminNettoye = destination.Replace("'", "''", StringComparison.Ordinal);
            var nomBase = _db.Database.GetDbConnection().Database!.Replace("'", "''", StringComparison.Ordinal);
            await _db.Database
                .ExecuteSqlRawAsync(
                    $"BACKUP DATABASE [{nomBase}] TO DISK = '{cheminNettoye}'",
                    ct)
                .ConfigureAwait(false);
#pragma warning restore EF1002
        }

        var info = new FileInfo(destination);
        return new SauvegardeDto(nomFichier, info.Length, info.CreationTimeUtc);
    }

    public Task<IReadOnlyList<SauvegardeDto>> ListerAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var fichiers = Directory
            .EnumerateFiles(_dossier)
            .Select(fichier => new FileInfo(fichier))
            .OrderByDescending(info => info.CreationTimeUtc)
            .Select(info => new SauvegardeDto(info.Name, info.Length, info.CreationTimeUtc))
            .ToList();
        return Task.FromResult<IReadOnlyList<SauvegardeDto>>(fichiers);
    }
}
