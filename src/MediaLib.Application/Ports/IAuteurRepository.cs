namespace MediaLib.Application.Ports;

using MediaLib.Domain.Entities;

public interface IAuteurRepository
{
    Task<Auteur?> TrouverParIdAsync(int id, CancellationToken ct = default);
    Task<bool> ExisteAsync(int id, CancellationToken ct = default);
    Task<List<Auteur>> ListeAsync(CancellationToken ct = default);
    Task<int> CompterLivresAsync(int auteurId, CancellationToken ct = default);
    Task AjouterAsync(Auteur auteur, CancellationToken ct = default);
    void Supprimer(Auteur auteur);
}
