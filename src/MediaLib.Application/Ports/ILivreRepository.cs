namespace MediaLib.Application.Ports;

using MediaLib.Domain.Entities;
using MediaLib.Shared.Dto;

public interface ILivreRepository
{
    Task<Livre?> TrouverParIdAsync(int id, CancellationToken ct = default);
    Task<Livre?> TrouverParIsbnAsync(string isbn, CancellationToken ct = default);
    Task<List<Livre>> ListeAsync(CancellationToken ct = default);
    Task<(List<Livre> Items, int Total)> RechercherAsync(LivreFiltre filtre, CancellationToken ct = default);
    Task AjouterAsync(Livre livre, CancellationToken ct = default);
    void Supprimer(Livre livre);
    Task<int> CompterAsync(CancellationToken ct = default);
}
