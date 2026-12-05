namespace MediaLib.Application.Ports;

using MediaLib.Domain.Entities;

public interface IExemplaireRepository
{
    Task<Exemplaire?> TrouverParIdAsync(int id, CancellationToken ct = default);
    Task<Exemplaire?> TrouverParCodeBarresAsync(string codeBarres, CancellationToken ct = default);
    Task<List<Exemplaire>> ParLivreAsync(int livreId, CancellationToken ct = default);
    Task<Exemplaire?> PremierDisponibleAsync(int livreId, CancellationToken ct = default);
    Task<int> CompterParLivreAsync(int livreId, CancellationToken ct = default);
    Task<int> CompterDisponiblesAsync(CancellationToken ct = default);
    Task AjouterAsync(Exemplaire exemplaire, CancellationToken ct = default);
    void Supprimer(Exemplaire exemplaire);
}
