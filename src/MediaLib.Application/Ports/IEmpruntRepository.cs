namespace MediaLib.Application.Ports;

using MediaLib.Domain.Entities;

public interface IEmpruntRepository
{
    Task<Emprunt?> TrouverParIdAsync(int id, CancellationToken ct = default);
    Task<List<Emprunt>> ParUtilisateurAsync(string utilisateurId, CancellationToken ct = default);
    Task<bool> AEmprunteAsync(string utilisateurId, int livreId, CancellationToken ct = default);
    Task<int> CompterEnCoursParUtilisateurAsync(string utilisateurId, CancellationToken ct = default);
    Task<int> CompterParLivreAsync(int livreId, CancellationToken ct = default);
    Task<int> CompterEnCoursParLivreAsync(int livreId, CancellationToken ct = default);
    Task<List<Emprunt>> EnRetardAsync(DateTimeOffset maintenant, CancellationToken ct = default);
    Task<List<Emprunt>> ListeAsync(CancellationToken ct = default);
    Task<(List<Emprunt> Items, int Total)> RechercherAsync(
        int page,
        int taille,
        bool enRetard,
        DateTimeOffset maintenant,
        CancellationToken ct = default);
    Task<int> CompterEnCoursAsync(CancellationToken ct = default);
    Task<int> CompterEnRetardAsync(DateTimeOffset maintenant, CancellationToken ct = default);
    Task<int> CompterAsync(CancellationToken ct = default);
    Task AjouterAsync(Emprunt emprunt, CancellationToken ct = default);
}
