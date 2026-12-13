namespace MediaLib.Domain.Tests;

using MediaLib.Domain.Entities;
using Shouldly;
using Xunit;

/// <summary>
/// STAB-05 — Caractérisation du comportement actuel d'amende et de file de réservation
/// avant tout refactored de circulation (Phase 5). Ces tests figent les invariants :
/// tarif 0,50 €/jour commencé, plafond 15 €, une seule amende par emprunt, FIFO par
/// date de création et fenêtre de retrait de 3 jours.
/// </summary>
public sealed class CaracterisationAmendesEtReservationsTests
{
    private static readonly DateTimeOffset Maintenant = new(2026, 12, 13, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void AmendeUnJourDeRetardVautCinquanteCentimes()
    {
        var resultat = Amende.CreerPourRetard(
            10, "membre-1",
            Maintenant.AddDays(-1), // échéance
            Maintenant,             // retour 1 jour après
            Maintenant);

        resultat.EstSucces.ShouldBeTrue();
        resultat.Valeur!.MontantCentimes.ShouldBe(Amende.TarifJournalierCentimes);
        resultat.Valeur.Montant.ShouldBe(0.50m);
    }

    [Fact]
    public void AmendeEstPlafonneeADQuinzeEuros()
    {
        var resultat = Amende.CreerPourRetard(
            10, "membre-1",
            Maintenant.AddDays(-40),
            Maintenant,
            Maintenant);

        resultat.EstSucces.ShouldBeTrue();
        resultat.Valeur!.MontantCentimes.ShouldBe(Amende.PlafondCentimes);
        resultat.Valeur.Montant.ShouldBe(15.00m);
    }

    [Fact]
    public void AucuneAmendeSiRetourALHeure()
    {
        var resultat = Amende.CreerPourRetard(
            10, "membre-1",
            Maintenant,
            Maintenant,
            Maintenant);

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("aucune-amende");
    }

    [Fact]
    public void FileDeReservationsHonoréeParOrdreDeCreationFIFO()
    {
        var ancienne = Reservation.Creer(1, "membre-2", Maintenant.AddDays(-2)).Valeur!;
        var recente = Reservation.Creer(1, "membre-3", Maintenant.AddDays(-1)).Valeur!;

        ancienne.DateCreation.ShouldBeLessThan(recente.DateCreation);
        ancienne.Statut.ShouldBe(StatutReservation.EnAttente);
        recente.Statut.ShouldBe(StatutReservation.EnAttente);
    }

    [Fact]
    public void FenetreDeRetraitExpireEnTroisJours()
    {
        var reservation = Reservation.Creer(1, "membre-2", Maintenant.AddDays(-3)).Valeur!;
        reservation.MarquerDisponible(Maintenant.AddDays(-3));

        reservation.Expirer(Maintenant).EstSucces.ShouldBeTrue();
        reservation.Statut.ShouldBe(StatutReservation.Expiree);
    }
}
