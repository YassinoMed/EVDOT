namespace MediaLib.Application.Ports;

using MediaLib.Domain.Entities;

public interface ICategorieRepository
{
    Task<Categorie?> TrouverParIdAsync(int id, CancellationToken ct = default);
    Task<bool> ExisteAsync(int id, CancellationToken ct = default);
    Task<List<Categorie>> ListeAsync(CancellationToken ct = default);
    Task<int> CompterLivresAsync(int categorieId, CancellationToken ct = default);
    Task AjouterAsync(Categorie categorie, CancellationToken ct = default);
    void Supprimer(Categorie categorie);
}
