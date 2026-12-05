namespace MediaLib.Application.Ports;

/// <summary>Stockage local des couvertures de livres.</summary>
public interface ICouvertureStorage
{
    Task<string> EnregistrerAsync(
        int livreId,
        Stream contenu,
        string extension,
        CancellationToken ct = default);

    Task<(Stream Contenu, string ContentType)?> LireAsync(
        int livreId,
        CancellationToken ct = default);

    Task SupprimerAsync(int livreId, CancellationToken ct = default);
}
