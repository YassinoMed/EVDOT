namespace MediaLib.Application.Services;

using MediaLib.Domain;

/// <summary>Téléversement et lecture des couvertures de livres.</summary>
public interface ICouvertureService
{
    Task<Resultat<string>> TeleverserAsync(
        int livreId,
        Stream contenu,
        string? contentType,
        long longueur,
        CancellationToken ct = default);

    Task<(Stream Contenu, string ContentType)?> LireAsync(int livreId, CancellationToken ct = default);

    Task<Resultat<bool>> SupprimerAsync(int livreId, CancellationToken ct = default);
}
