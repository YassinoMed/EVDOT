namespace MediaLib.Application.Ports;

using MediaLib.Domain.Entities;

public interface IAvisRepository
{
    Task<Avis?> TrouverParIdAsync(int id, CancellationToken ct = default);
    Task<List<Avis>> ParLivreApprouvesAsync(int livreId, CancellationToken ct = default);
    Task<List<Avis>> ParUtilisateurAsync(string utilisateurId, CancellationToken ct = default);
    Task<bool> ExisteAsync(string utilisateurId, int livreId, CancellationToken ct = default);
    Task<(List<Avis> Items, int Total)> RechercherAsync(
        string? statut,
        int page,
        int taille,
        CancellationToken ct = default);
    Task<int> CompterEnAttenteAsync(CancellationToken ct = default);
    Task<(double? Moyenne, int Nombre)> MoyenneParLivreAsync(int livreId, CancellationToken ct = default);
    Task<IReadOnlyDictionary<int, (double Moyenne, int Nombre)>> MoyennesParLivresAsync(
        IReadOnlyCollection<int> livreIds,
        CancellationToken ct = default);
    Task AjouterAsync(Avis avis, CancellationToken ct = default);
}
