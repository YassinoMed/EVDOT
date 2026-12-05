namespace MediaLib.Application.Services;

using MediaLib.Domain;
using MediaLib.Shared.Dto;

public interface IReservationService
{
    Task<Resultat<ReservationDto>> CreerAsync(
        string utilisateurId,
        ReservationCreer dto,
        CancellationToken ct = default);

    Task<Resultat<bool>> AnnulerAsync(
        int reservationId,
        string utilisateurId,
        bool peutGererCatalogue,
        CancellationToken ct = default);

    Task<List<ReservationDto>> MesReservationsAsync(string utilisateurId, CancellationToken ct = default);

    Task<List<ReservationAdminDto>> ListerAsync(bool activesSeulement, CancellationToken ct = default);
}
