namespace MediaLib.Application.Ports;

using MediaLib.Domain.Entities;

public interface IReservationRepository
{
    Task<Reservation?> TrouverParIdAsync(int id, CancellationToken ct = default);
    Task<List<Reservation>> ParUtilisateurAsync(string utilisateurId, CancellationToken ct = default);
    Task<List<Reservation>> ParLivreAsync(int livreId, CancellationToken ct = default);
    Task<List<Reservation>> ListeAsync(CancellationToken ct = default);
    Task<bool> ExisteActiveAsync(string utilisateurId, int livreId, CancellationToken ct = default);
    Task<int> CompterActivesParUtilisateurAsync(string utilisateurId, CancellationToken ct = default);
    Task<int> CompterActivesParLivreAsync(int livreId, CancellationToken ct = default);
    Task<int> CompterEnAttenteAsync(CancellationToken ct = default);
    Task<Reservation?> PremierEnAttenteAsync(int livreId, CancellationToken ct = default);
    Task AjouterAsync(Reservation reservation, CancellationToken ct = default);
}
