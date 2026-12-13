namespace MediaLib.Application.Ports;

using MediaLib.Domain.Entities;

public interface IFavoriRepository
{
    Task<Favori?> TrouverAsync(string utilisateurId, int livreId, CancellationToken ct = default);
    Task<bool> ExisteAsync(string utilisateurId, int livreId, CancellationToken ct = default);
    Task<List<Favori>> ListerTousAsync(CancellationToken ct = default);
    Task<List<Favori>> ParUtilisateurAsync(string utilisateurId, CancellationToken ct = default);
    Task<int> CompterParUtilisateurAsync(string utilisateurId, CancellationToken ct = default);
    Task AjouterAsync(Favori favori, CancellationToken ct = default);
    void Supprimer(Favori favori);
}
