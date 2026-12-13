namespace MediaLib.Application.Tests;

using MediaLib.Application.Services;
using MediaLib.Application.Tests.Fakes;
using MediaLib.Domain.Entities;
using MediaLib.Shared.Dto;
using Shouldly;
using Xunit;

public sealed class ReservationsCrudTests
{
    [Fact]
    public async Task ReservationCreerAsyncLivreDisponiblePasseEnRetrait()
    {
        var contexte = CreerContexte();
        contexte.Uow.LivreItems.Add(DonneesEssai.Livre(1, nombreExemplaires: 3, nombreDisponibles: 2));
        contexte.Utilisateurs.Ajouter(DonneesEssai.Utilisateur());

        var resultat = await contexte.Service.CreerAsync("membre-1", new ReservationCreer { LivreId = 1 });

        resultat.EstSucces.ShouldBeTrue();
        resultat.Valeur!.Statut.ShouldBe("Disponible");
        resultat.Valeur.DateExpiration.ShouldNotBeNull();
    }

    [Fact]
    public async Task ReservationCreerAsyncLivreIndisponibleResteEnAttente()
    {
        var contexte = CreerContexte();
        contexte.Uow.LivreItems.Add(DonneesEssai.Livre(1, nombreExemplaires: 1, nombreDisponibles: 0));
        contexte.Utilisateurs.Ajouter(DonneesEssai.Utilisateur());

        var resultat = await contexte.Service.CreerAsync("membre-1", new ReservationCreer { LivreId = 1 });

        resultat.EstSucces.ShouldBeTrue();
        resultat.Valeur!.Statut.ShouldBe("EnAttente");
        resultat.Valeur.DateExpiration.ShouldBeNull();
    }

    [Fact]
    public async Task ReservationCreerAsyncDoublonActifRefuse()
    {
        var contexte = CreerContexte();
        contexte.Uow.LivreItems.Add(DonneesEssai.Livre(1, nombreExemplaires: 1, nombreDisponibles: 0));
        contexte.Utilisateurs.Ajouter(DonneesEssai.Utilisateur());
        contexte.Uow.ReservationItems.Add(new Reservation(1, 1, "membre-1", DonneesEssai.Maintenant));

        var resultat = await contexte.Service.CreerAsync("membre-1", new ReservationCreer { LivreId = 1 });

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("reservation-existe");
    }

    [Fact]
    public async Task ReservationCreerAsyncLimiteTroisRefusee()
    {
        var contexte = CreerContexte();
        contexte.Utilisateurs.Ajouter(DonneesEssai.Utilisateur());
        contexte.Uow.LivreItems.Add(DonneesEssai.Livre(9, isbn: "9780000000009"));
        for (var index = 1; index <= 3; index++)
        {
            contexte.Uow.ReservationItems.Add(
                new Reservation(index, index, "membre-1", DonneesEssai.Maintenant));
        }

        var resultat = await contexte.Service.CreerAsync("membre-1", new ReservationCreer { LivreId = 9 });

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("limite-reservations");
    }

    [Fact]
    public async Task ReservationCreerAsyncEmpruntEnCoursRefuse()
    {
        var contexte = CreerContexte();
        contexte.Uow.LivreItems.Add(DonneesEssai.Livre(1, nombreExemplaires: 1, nombreDisponibles: 0));
        contexte.Utilisateurs.Ajouter(DonneesEssai.Utilisateur());
        contexte.Uow.EmpruntItems.Add(new Emprunt(10, 1, "membre-1", DonneesEssai.Maintenant.AddDays(-1)));

        var resultat = await contexte.Service.CreerAsync("membre-1", new ReservationCreer { LivreId = 1 });

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("reservation-emprunt-en-cours");
    }

    [Fact]
    public async Task ReservationCreerAsyncCompteVerrouilleRefuse()
    {
        var contexte = CreerContexte();
        contexte.Uow.LivreItems.Add(DonneesEssai.Livre(1));
        var utilisateur = new Utilisateur(
            "membre-1",
            "membre-1@exemple.test",
            "Membre",
            "Essai",
            DonneesEssai.Maintenant,
            actif: true,
            lockoutEnd: DonneesEssai.Maintenant.AddMinutes(5));
        contexte.Utilisateurs.Ajouter(utilisateur);

        var resultat = await contexte.Service.CreerAsync("membre-1", new ReservationCreer { LivreId = 1 });

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("identifiants-invalides");
    }

    [Fact]
    public async Task ReservationCreerAsyncLivreInconnuRefuse()
    {
        var contexte = CreerContexte();
        contexte.Utilisateurs.Ajouter(DonneesEssai.Utilisateur());

        var resultat = await contexte.Service.CreerAsync("membre-1", new ReservationCreer { LivreId = 99 });

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("livre-introuvable");
    }

    [Fact]
    public async Task ReservationAnnulerAsyncPromeutLeSuivantEtNotifie()
    {
        var contexte = CreerContexte();
        // Livre indisponible : les deux réservations restent en attente (rang 1 et 2).
        contexte.Uow.LivreItems.Add(DonneesEssai.Livre(1, nombreExemplaires: 1, nombreDisponibles: 0));
        contexte.Utilisateurs.Ajouter(DonneesEssai.Utilisateur("membre-1"));
        contexte.Utilisateurs.Ajouter(DonneesEssai.Utilisateur("membre-2"));
        contexte.Utilisateurs.Ajouter(DonneesEssai.Utilisateur("membre-3"));
        contexte.Uow.ReservationItems.Add(new Reservation(1, 1, "membre-1", DonneesEssai.Maintenant));
        contexte.Uow.ReservationItems.Add(new Reservation(
            2, 1, "membre-2", DonneesEssai.Maintenant.AddMinutes(1)));

        // Un retour libère un exemplaire : la première réservation passe « Disponible ».
        var emprunts = new EmpruntService(
            contexte.Uow, contexte.Utilisateurs, new FakeTransactionManager(),
            new FakeClock(DonneesEssai.Maintenant));
        contexte.Uow.EmpruntItems.Add(new Emprunt(10, 1, "membre-3", DonneesEssai.Maintenant.AddDays(-1)));
        (await emprunts.RetournerAsync(10, "membre-3", peutGererCatalogue: false)).EstSucces.ShouldBeTrue();
        contexte.Uow.ReservationItems[0].Statut.ShouldBe(StatutReservation.Disponible);
        contexte.Uow.ReservationItems[1].Statut.ShouldBe(StatutReservation.EnAttente);

        // La première annule : la deuxième est promue et notifiée.
        var annulation = await contexte.Service.AnnulerAsync(1, "membre-1", peutGererCatalogue: false);

        annulation.EstSucces.ShouldBeTrue();
        contexte.Uow.ReservationItems[0].Statut.ShouldBe(StatutReservation.Annulee);
        contexte.Uow.ReservationItems[1].Statut.ShouldBe(StatutReservation.Disponible);
        contexte.Uow.NotificationItems.ShouldContain(notification =>
            notification.UtilisateurId == "membre-2"
            && notification.Type == TypeNotification.ReservationDisponible);
    }

    [Fact]
    public async Task ReservationAnnulerAsyncDejaTraiteeRefuse()
    {
        var contexte = CreerContexte();
        contexte.Utilisateurs.Ajouter(DonneesEssai.Utilisateur());
        var reservation = new Reservation(1, 1, "membre-1", DonneesEssai.Maintenant);
        reservation.Annuler(DonneesEssai.Maintenant);
        contexte.Uow.ReservationItems.Add(reservation);

        var resultat = await contexte.Service.AnnulerAsync(1, "membre-1", peutGererCatalogue: false);

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("reservation-deja-traitee");
    }

    [Fact]
    public async Task ReservationAnnulerAsyncDAutruiRefuse()
    {
        var contexte = CreerContexte();
        contexte.Utilisateurs.Ajouter(DonneesEssai.Utilisateur("membre-2"));
        contexte.Uow.ReservationItems.Add(new Reservation(1, 1, "membre-2", DonneesEssai.Maintenant));

        var resultat = await contexte.Service.AnnulerAsync(1, "membre-1", peutGererCatalogue: false);

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("reservation-introuvable");
    }

    [Fact]
    public async Task ReservationMesReservationsAsyncExposeStatutEtRang()
    {
        var contexte = CreerContexte();
        contexte.Uow.LivreItems.Add(DonneesEssai.Livre(1, nombreExemplaires: 1, nombreDisponibles: 0));
        contexte.Utilisateurs.Ajouter(DonneesEssai.Utilisateur());
        contexte.Uow.ReservationItems.Add(new Reservation(1, 1, "membre-1", DonneesEssai.Maintenant));
        contexte.Uow.ReservationItems.Add(
            new Reservation(2, 1, "membre-1", DonneesEssai.Maintenant.AddMinutes(1)));

        var reservations = await contexte.Service.MesReservationsAsync("membre-1");

        reservations.Count.ShouldBe(2);
        reservations.ShouldContain(reservation => reservation.Statut == "EnAttente" && reservation.Rang == 2);
    }

    [Fact]
    public async Task ReservationListerAsyncFiltreLesActives()
    {
        var contexte = CreerContexte();
        contexte.Utilisateurs.Ajouter(DonneesEssai.Utilisateur());
        contexte.Uow.ReservationItems.Add(new Reservation(1, 1, "membre-1", DonneesEssai.Maintenant));
        var annulee = new Reservation(2, 2, "membre-2", DonneesEssai.Maintenant);
        annulee.Annuler(DonneesEssai.Maintenant);
        contexte.Uow.ReservationItems.Add(annulee);

        var actives = await contexte.Service.ListerAsync(activesSeulement: true);
        var toutes = await contexte.Service.ListerAsync(activesSeulement: false);

        actives.Count.ShouldBe(1);
        toutes.Count.ShouldBe(2);
    }

    private static TestContexte CreerContexte()
    {
        var uow = new FakeUnitOfWork();
        var utilisateurs = new FakeUtilisateurRepository();
        var clock = new FakeClock(DonneesEssai.Maintenant);

        return new TestContexte(
            uow,
            utilisateurs,
            new ReservationService(uow, utilisateurs, clock, new FakeTransactionManager()));
    }

    private sealed record TestContexte(
        FakeUnitOfWork Uow,
        FakeUtilisateurRepository Utilisateurs,
        ReservationService Service);
}
