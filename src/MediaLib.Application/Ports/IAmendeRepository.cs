namespace MediaLib.Application.Ports;

using MediaLib.Domain.Entities;

public interface IAmendeRepository
{
    Task<Amende?> TrouverParIdAsync(int id, CancellationToken ct = default);
    Task<List<Amende>> ParUtilisateurAsync(string utilisateurId, CancellationToken ct = default);
    Task<List<Amende>> ListeAsync(CancellationToken ct = default);
    Task<int> CompterImpayeesAsync(CancellationToken ct = default);
    Task<int> SommeImpayeeCentimesAsync(CancellationToken ct = default);
    Task AjouterAsync(Amende amende, CancellationToken ct = default);
}
