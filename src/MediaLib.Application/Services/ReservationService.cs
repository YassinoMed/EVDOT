namespace MediaLib.Application.Services;

using MediaLib.Application.Observabilite;
using MediaLib.Application.Ports;
using MediaLib.Domain;
using MediaLib.Domain.Entities;
using MediaLib.Shared.Dto;

public sealed class ReservationService : IReservationService
{
    private readonly IUnitOfWork _uow;
    private readonly IUtilisateurRepository _utilisateurs;
    private readonly IClock _clock;
    private readonly ITransactionManager _transactions;

    public ReservationService(
        IUnitOfWork uow,
        IUtilisateurRepository utilisateurs,
        IClock clock,
        ITransactionManager transactions)
    {
        _uow = uow;
        _utilisateurs = utilisateurs;
        _clock = clock;
        _transactions = transactions;
    }

    public async Task<Resultat<ReservationDto>> CreerAsync(
        string utilisateurId,
        ReservationCreer dto,
        CancellationToken ct = default)
    {
        var utilisateur = await _utilisateurs.TrouverParIdAsync(utilisateurId, ct).ConfigureAwait(false);
        if (utilisateur is null)
        {
            return Resultat<ReservationDto>.Echec(ErreurMetier.UtilisateurIntrouvable);
        }

        if (!utilisateur.Actif || utilisateur.EstVerrouille(_clock.UtcNow))
        {
            return Resultat<ReservationDto>.Echec(ErreurMetier.IdentifiantsInvalides);
        }

        var livre = await _uow.Livres.TrouverParIdAsync(dto.LivreId, ct).ConfigureAwait(false);
        if (livre is null)
        {
            return Resultat<ReservationDto>.Echec(ErreurMetier.LivreIntrouvable);
        }

        var empruntsUtilisateur = await _uow.Emprunts
            .ParUtilisateurAsync(utilisateurId, ct)
            .ConfigureAwait(false);
        if (empruntsUtilisateur.Any(emprunt =>
                emprunt.LivreId == dto.LivreId && emprunt.DateRetourEffective is null))
        {
            return Resultat<ReservationDto>.Echec(ErreursMetier.ReservationEmpruntEnCours);
        }

        if (await _uow.Reservations
                .ExisteActiveAsync(utilisateurId, dto.LivreId, ct)
                .ConfigureAwait(false))
        {
            return Resultat<ReservationDto>.Echec(ErreursMetier.ReservationExiste);
        }

        var actives = await _uow.Reservations
            .CompterActivesParUtilisateurAsync(utilisateurId, ct)
            .ConfigureAwait(false);
        if (actives >= Reservation.ReservationsActivesMax)
        {
            return Resultat<ReservationDto>.Echec(ErreursMetier.LimiteReservationsAtteinte);
        }

        // Transaction sérialisable : le rang FIFO dépend du comptage des réservations
        // antérieures — deux créations simultanées doivent se voir mutuellement
        // (sinon les deux obtiennent le rang 1, cf. test CirculationConcurrenceTests).
        await using var portee = await _transactions
            .BeginSerializableTransactionAsync(ct)
            .ConfigureAwait(false);
        try
        {
            var creation = Reservation.Creer(dto.LivreId, utilisateurId, _clock.UtcNow);
            if (!creation.EstSucces)
            {
                await portee.RollbackAsync(ct).ConfigureAwait(false);
                return Resultat<ReservationDto>.Echec(creation.Erreur!);
            }

            var reservation = creation.Valeur!;
            if (livre.NombreDisponibles > 0)
            {
                reservation.MarquerDisponible(_clock.UtcNow);
            }

            await _uow.Reservations.AjouterAsync(reservation, ct).ConfigureAwait(false);
            await _uow.EnregistrerAsync(ct).ConfigureAwait(false);
            await portee.CommitAsync(ct).ConfigureAwait(false);
            MetriquesMetier.ReservationCreee();

            return Resultat<ReservationDto>.Succes(
                await MapperAsync(reservation, livre, utilisateurId, ct).ConfigureAwait(false));
        }
        catch
        {
            await portee.RollbackAsync(ct).ConfigureAwait(false);
            throw;
        }
    }

    public async Task<Resultat<bool>> AnnulerAsync(
        int reservationId,
        string utilisateurId,
        bool peutGererCatalogue,
        CancellationToken ct = default)
    {
        var reservation = await _uow.Reservations
            .TrouverParIdAsync(reservationId, ct)
            .ConfigureAwait(false);
        if (reservation is null
            || (reservation.UtilisateurId != utilisateurId && !peutGererCatalogue))
        {
            return Resultat<bool>.Echec(ErreursMetier.ReservationIntrouvable);
        }

        var annulation = reservation.Annuler(_clock.UtcNow);
        if (!annulation.EstSucces)
        {
            return Resultat<bool>.Echec(annulation.Erreur!);
        }

        await PromouvoirSuivanteSiNecessaireAsync(reservation, ct).ConfigureAwait(false);
        await _uow.EnregistrerAsync(ct).ConfigureAwait(false);
        MetriquesMetier.ReservationAnnulee();
        return Resultat<bool>.Succes(true);
    }

    public async Task<List<ReservationDto>> MesReservationsAsync(
        string utilisateurId,
        CancellationToken ct = default)
    {
        var reservations = await _uow.Reservations
            .ParUtilisateurAsync(utilisateurId, ct)
            .ConfigureAwait(false);
        if (reservations.Count == 0)
        {
            return [];
        }

        var livres = await _uow.Livres.ListeAsync(ct).ConfigureAwait(false);
        var auteurs = await _uow.Auteurs.ListeAsync(ct).ConfigureAwait(false);
        var livreParId = livres.ToDictionary(livre => livre.Id);
        var auteurParId = auteurs.ToDictionary(auteur => auteur.Id);

        return reservations
            .OrderByDescending(reservation => reservation.EstActive)
            .ThenByDescending(reservation => reservation.DateCreation)
            .Select(reservation =>
            {
                var livre = livreParId.GetValueOrDefault(reservation.LivreId);
                var auteur = livre is null ? null : auteurParId.GetValueOrDefault(livre.AuteurId);
                return new ReservationDto(
                    reservation.Id,
                    reservation.LivreId,
                    livre?.Titre ?? string.Empty,
                    auteur?.NomComplet ?? string.Empty,
                    livre?.CouvertureUrl,
                    reservation.DateCreation,
                    reservation.Statut.ToString(),
                    CalculerRang(reservation, reservations, livre?.Id ?? 0),
                    reservation.DateExpiration);
            })
            .ToList();
    }

    public async Task<List<ReservationAdminDto>> ListerAsync(
        bool activesSeulement,
        CancellationToken ct = default)
    {
        var reservations = await _uow.Reservations.ListeAsync(ct).ConfigureAwait(false);
        if (activesSeulement)
        {
            reservations = reservations.Where(reservation => reservation.EstActive).ToList();
        }

        var livres = await _uow.Livres.ListeAsync(ct).ConfigureAwait(false);
        var livreParId = livres.ToDictionary(livre => livre.Id);

        var resultat = new List<ReservationAdminDto>(reservations.Count);
        foreach (var reservation in reservations.OrderByDescending(item => item.DateCreation))
        {
            var utilisateur = await _utilisateurs
                .TrouverParIdAsync(reservation.UtilisateurId, ct)
                .ConfigureAwait(false);
            var livre = livreParId.GetValueOrDefault(reservation.LivreId);

            resultat.Add(new ReservationAdminDto(
                reservation.Id,
                reservation.LivreId,
                livre?.Titre ?? string.Empty,
                reservation.UtilisateurId,
                utilisateur?.Email ?? string.Empty,
                utilisateur?.NomComplet ?? string.Empty,
                reservation.DateCreation,
                reservation.Statut.ToString(),
                reservation.DateExpiration));
        }

        return resultat;
    }

    private static int? CalculerRang(
        Reservation reservation,
        IReadOnlyList<Reservation> toutes,
        int livreId)
    {
        if (reservation.Statut != StatutReservation.EnAttente)
        {
            return null;
        }

        return toutes.Count(item =>
            item.LivreId == livreId
            && item.Statut == StatutReservation.EnAttente
            && (item.DateCreation < reservation.DateCreation
                // Départage par Id : deux réservations créées dans la même horloge (concurrence)
                // doivent obtenir des rangs distincts, alignés sur l'ordre FIFO faisant foi (par Id).
                || (item.DateCreation == reservation.DateCreation && item.Id < reservation.Id))) + 1;
    }

    private async Task<ReservationDto> MapperAsync(
        Reservation reservation,
        Livre livre,
        string utilisateurId,
        CancellationToken ct)
    {
        var auteur = await _uow.Auteurs.TrouverParIdAsync(livre.AuteurId, ct).ConfigureAwait(false);
        var reservations = await _uow.Reservations
            .ParLivreAsync(livre.Id, ct)
            .ConfigureAwait(false);

        return new ReservationDto(
            reservation.Id,
            reservation.LivreId,
            livre.Titre,
            auteur?.NomComplet ?? string.Empty,
            livre.CouvertureUrl,
            reservation.DateCreation,
            reservation.Statut.ToString(),
            CalculerRang(reservation, reservations, livre.Id),
            reservation.DateExpiration);
    }

    private async Task PromouvoirSuivanteSiNecessaireAsync(Reservation annulee, CancellationToken ct)
    {
        var livre = await _uow.Livres
            .TrouverParIdAsync(annulee.LivreId, ct)
            .ConfigureAwait(false);
        if (livre is null || livre.NombreDisponibles <= 0)
        {
            return;
        }

        var suivante = await _uow.Reservations
            .PremierEnAttenteAsync(annulee.LivreId, ct)
            .ConfigureAwait(false);
        if (suivante is null)
        {
            return;
        }

        var maintenant = _clock.UtcNow;
        if (suivante.MarquerDisponible(maintenant).EstSucces)
        {
            await _uow.Notifications.AjouterAsync(
                Notification.Creer(
                    suivante.UtilisateurId,
                    TypeNotification.ReservationDisponible,
                    "Livre disponible",
                    $"« {livre.Titre} » vous est réservé. Retirez-le avant le {suivante.DateExpiration:dd/MM/yyyy}.",
                    "/reservations",
                    maintenant),
                ct).ConfigureAwait(false);
        }
    }
}
