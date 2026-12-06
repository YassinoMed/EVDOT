namespace MediaLib.Infrastructure.Data.Repositories;

using MediaLib.Application.Ports;
using MediaLib.Domain.Entities;
using Microsoft.EntityFrameworkCore;

public sealed class EfReservationRepository : IReservationRepository
{
    private readonly AppDbContext _db;

    public EfReservationRepository(AppDbContext db) => _db = db;

    public Task<Reservation?> TrouverParIdAsync(int id, CancellationToken ct = default) =>
        _db.Reservations.FirstOrDefaultAsync(reservation => reservation.Id == id, ct);

    public Task<List<Reservation>> ParUtilisateurAsync(
        string utilisateurId,
        CancellationToken ct = default) =>
        _db.Reservations
            .AsNoTracking()
            .Where(reservation => reservation.UtilisateurId == utilisateurId)
            .ToListAsync(ct);

    public Task<List<Reservation>> ParLivreAsync(int livreId, CancellationToken ct = default) =>
        // L'ordre de file d'attente est l'ordre d'insertion : Id croissant (ordre valable sur tous les fournisseurs).
        _db.Reservations
            .AsNoTracking()
            .Where(reservation => reservation.LivreId == livreId)
            .OrderBy(reservation => reservation.Id)
            .ToListAsync(ct);

    public Task<List<Reservation>> ListeAsync(CancellationToken ct = default) =>
        _db.Reservations.AsNoTracking().ToListAsync(ct);

    public Task<bool> ExisteActiveAsync(
        string utilisateurId,
        int livreId,
        CancellationToken ct = default) =>
        _db.Reservations.AnyAsync(reservation =>
            reservation.UtilisateurId == utilisateurId
            && reservation.LivreId == livreId
            && (reservation.Statut == StatutReservation.EnAttente
                || reservation.Statut == StatutReservation.Disponible),
            ct);

    public Task<int> CompterActivesParUtilisateurAsync(
        string utilisateurId,
        CancellationToken ct = default) =>
        _db.Reservations.CountAsync(reservation =>
            reservation.UtilisateurId == utilisateurId
            && (reservation.Statut == StatutReservation.EnAttente
                || reservation.Statut == StatutReservation.Disponible),
            ct);

    public Task<int> CompterActivesParLivreAsync(int livreId, CancellationToken ct = default) =>
        _db.Reservations.CountAsync(reservation =>
            reservation.LivreId == livreId
            && (reservation.Statut == StatutReservation.EnAttente
                || reservation.Statut == StatutReservation.Disponible),
            ct);

    public Task<int> CompterEnAttenteAsync(CancellationToken ct = default) =>
        _db.Reservations.CountAsync(
            reservation => reservation.Statut == StatutReservation.EnAttente,
            ct);

    public Task<Reservation?> PremierEnAttenteAsync(int livreId, CancellationToken ct = default) =>
        _db.Reservations
            .Where(reservation =>
                reservation.LivreId == livreId
                && reservation.Statut == StatutReservation.EnAttente)
            .OrderBy(reservation => reservation.Id)
            .FirstOrDefaultAsync(ct);

    public Task AjouterAsync(Reservation reservation, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(reservation);
        _db.Reservations.Add(reservation);
        return Task.CompletedTask;
    }
}
