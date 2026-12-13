namespace MediaLib.Application.Tests;

using MediaLib.Application.Services;
using MediaLib.Application.Tests.Fakes;
using MediaLib.Domain;
using MediaLib.Domain.Entities;
using MediaLib.Shared.Dto;
using Shouldly;
using Xunit;

public sealed class EmpruntsCrudTests
{
    [Fact]
    public async Task EmpruntCreerAsyncSuccesDecrementLeStock()
    {
        var contexte = CreerContexte();
        contexte.Uow.LivreItems.Add(DonneesEssai.Livre(1, nombreExemplaires: 3, nombreDisponibles: 2));
        contexte.Utilisateurs.Ajouter(DonneesEssai.Utilisateur());

        var resultat = await contexte.Service.EmprunterAsync("membre-1", new EmpruntCreer { LivreId = 1 });

        resultat.EstSucces.ShouldBeTrue();
        resultat.Valeur!.DateRetourPrevue.ShouldBe(DonneesEssai.Maintenant.AddDays(21));
        contexte.Uow.LivreItems[0].NombreDisponibles.ShouldBe(1);
        contexte.Uow.EmpruntItems.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task EmpruntCreerAsyncLivreIndisponibleRefuse()
    {
        var contexte = CreerContexte();
        contexte.Uow.LivreItems.Add(DonneesEssai.Livre(1, nombreExemplaires: 1, nombreDisponibles: 0));
        contexte.Utilisateurs.Ajouter(DonneesEssai.Utilisateur());

        var resultat = await contexte.Service.EmprunterAsync("membre-1", new EmpruntCreer { LivreId = 1 });

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("indisponible");
        contexte.Uow.EmpruntItems.ShouldBeEmpty();
    }

    [Fact]
    public async Task EmpruntCreerAsyncLivreInconnuRefuse()
    {
        var contexte = CreerContexte();
        contexte.Utilisateurs.Ajouter(DonneesEssai.Utilisateur());

        var resultat = await contexte.Service.EmprunterAsync("membre-1", new EmpruntCreer { LivreId = 99 });

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("livre-introuvable");
    }

    [Fact]
    public async Task EmpruntCreerAsyncUtilisateurInconnuRefuse()
    {
        var contexte = CreerContexte();
        contexte.Uow.LivreItems.Add(DonneesEssai.Livre(1));

        var resultat = await contexte.Service.EmprunterAsync("fantome", new EmpruntCreer { LivreId = 1 });

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("utilisateur-introuvable");
    }

    [Fact]
    public async Task EmpruntCreerAsyncHonoreLaReservationDuMembre()
    {
        var contexte = CreerContexte();
        contexte.Uow.LivreItems.Add(DonneesEssai.Livre(1, nombreExemplaires: 2, nombreDisponibles: 1));
        contexte.Utilisateurs.Ajouter(DonneesEssai.Utilisateur());
        contexte.Uow.ReservationItems.Add(new Reservation(1, 1, "membre-1", DonneesEssai.Maintenant));

        var resultat = await contexte.Service.EmprunterAsync("membre-1", new EmpruntCreer { LivreId = 1 });

        resultat.EstSucces.ShouldBeTrue();
        contexte.Uow.ReservationItems[0].Statut.ShouldBe(StatutReservation.Honoree);
    }

    [Fact]
    public async Task EmpruntRetourAsyncSuccesReincrementeLeStock()
    {
        var contexte = CreerContexte();
        contexte.Uow.LivreItems.Add(DonneesEssai.Livre(1, nombreExemplaires: 2, nombreDisponibles: 1));
        contexte.Uow.EmpruntItems.Add(new Emprunt(10, 1, "membre-1", DonneesEssai.Maintenant.AddDays(-1)));

        var resultat = await contexte.Service.RetournerAsync(10, "membre-1", peutGererCatalogue: false);

        resultat.EstSucces.ShouldBeTrue();
        contexte.Uow.LivreItems[0].NombreDisponibles.ShouldBe(2);
        contexte.Uow.EmpruntItems[0].DateRetourEffective.ShouldNotBeNull();
        contexte.Uow.AmendeItems.ShouldBeEmpty();
    }

    [Fact]
    public async Task EmpruntRetourAsyncRetardGenereAmendeEtNotification()
    {
        var contexte = CreerContexte();
        contexte.Uow.LivreItems.Add(DonneesEssai.Livre(1, nombreExemplaires: 1, nombreDisponibles: 0));
        contexte.Uow.EmpruntItems.Add(new Emprunt(10, 1, "membre-1", DonneesEssai.Maintenant.AddDays(-23)));

        var resultat = await contexte.Service.RetournerAsync(10, "membre-1", peutGererCatalogue: false);

        resultat.EstSucces.ShouldBeTrue();
        contexte.Uow.AmendeItems.ShouldHaveSingleItem();
        contexte.Uow.AmendeItems[0].MontantCentimes.ShouldBe(100);
        contexte.Uow.AmendeItems[0].UtilisateurId.ShouldBe("membre-1");
        contexte.Uow.NotificationItems.ShouldContain(notification =>
            notification.Type == TypeNotification.Amende
            && notification.UtilisateurId == "membre-1");
    }

    [Fact]
    public async Task EmpruntRetourAsyncPromeutLaReservationSuivante()
    {
        var contexte = CreerContexte();
        contexte.Uow.LivreItems.Add(DonneesEssai.Livre(1, nombreExemplaires: 1, nombreDisponibles: 0));
        contexte.Uow.EmpruntItems.Add(new Emprunt(10, 1, "membre-1", DonneesEssai.Maintenant.AddDays(-1)));
        contexte.Uow.ReservationItems.Add(new Reservation(1, 1, "membre-2", DonneesEssai.Maintenant));

        var resultat = await contexte.Service.RetournerAsync(10, "membre-1", peutGererCatalogue: false);

        resultat.EstSucces.ShouldBeTrue();
        contexte.Uow.ReservationItems[0].Statut.ShouldBe(StatutReservation.Disponible);
        contexte.Uow.NotificationItems.ShouldContain(notification =>
            notification.UtilisateurId == "membre-2"
            && notification.Type == TypeNotification.ReservationDisponible);
    }

    [Fact]
    public async Task EmpruntRetourAsyncDejaRenduRefuse()
    {
        var contexte = CreerContexte();
        contexte.Uow.LivreItems.Add(DonneesEssai.Livre(1));
        var emprunt = new Emprunt(10, 1, "membre-1", DonneesEssai.Maintenant.AddDays(-1));
        emprunt.Retourner(DonneesEssai.Maintenant);
        contexte.Uow.EmpruntItems.Add(emprunt);

        var resultat = await contexte.Service.RetournerAsync(10, "membre-1", peutGererCatalogue: false);

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("deja-rendu");
    }

    [Fact]
    public async Task EmpruntProlongerAsyncSuccesPousseLEcheance()
    {
        var contexte = CreerContexte();
        contexte.Uow.LivreItems.Add(DonneesEssai.Livre(1));
        contexte.Uow.EmpruntItems.Add(new Emprunt(10, 1, "membre-1", DonneesEssai.Maintenant.AddDays(-1)));

        var resultat = await contexte.Service.ProlongerAsync(10, "membre-1", peutGererCatalogue: false);

        resultat.EstSucces.ShouldBeTrue();
        resultat.Valeur!.NombreProlongations.ShouldBe(1);
        resultat.Valeur.DateRetourPrevue.ShouldBe(DonneesEssai.Maintenant.AddDays(20).AddDays(21));
    }

    [Fact]
    public async Task EmpruntProlongerAsyncLimiteDeuxRefusee()
    {
        var contexte = CreerContexte();
        contexte.Uow.LivreItems.Add(DonneesEssai.Livre(1));
        contexte.Uow.EmpruntItems.Add(new Emprunt(10, 1, "membre-1", DonneesEssai.Maintenant.AddDays(-1)));

        await contexte.Service.ProlongerAsync(10, "membre-1", peutGererCatalogue: false);
        await contexte.Service.ProlongerAsync(10, "membre-1", peutGererCatalogue: false);
        var troisieme = await contexte.Service.ProlongerAsync(10, "membre-1", peutGererCatalogue: false);

        troisieme.EstSucces.ShouldBeFalse();
        troisieme.Erreur!.Code.ShouldBe("limite-prolongations");
        contexte.Uow.EmpruntItems[0].NombreProlongations.ShouldBe(2);
    }

    [Fact]
    public async Task EmpruntProlongerAsyncEnRetardRefusee()
    {
        var contexte = CreerContexte();
        contexte.Uow.LivreItems.Add(DonneesEssai.Livre(1));
        contexte.Uow.EmpruntItems.Add(new Emprunt(10, 1, "membre-1", DonneesEssai.Maintenant.AddDays(-23)));

        var resultat = await contexte.Service.ProlongerAsync(10, "membre-1", peutGererCatalogue: false);

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("emprunt-en-retard");
    }

    [Fact]
    public async Task EmpruntProlongerAsyncFileAttenteRefusee()
    {
        var contexte = CreerContexte();
        contexte.Uow.LivreItems.Add(DonneesEssai.Livre(1));
        contexte.Uow.EmpruntItems.Add(new Emprunt(10, 1, "membre-1", DonneesEssai.Maintenant.AddDays(-1)));
        contexte.Uow.ReservationItems.Add(new Reservation(1, 1, "membre-2", DonneesEssai.Maintenant));

        var resultat = await contexte.Service.ProlongerAsync(10, "membre-1", peutGererCatalogue: false);

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("reservation-en-attente");
        contexte.Uow.EmpruntItems[0].NombreProlongations.ShouldBe(0);
    }

    [Fact]
    public async Task EmpruntProlongerAsyncDAutruiRefuse()
    {
        var contexte = CreerContexte();
        contexte.Uow.LivreItems.Add(DonneesEssai.Livre(1));
        contexte.Uow.EmpruntItems.Add(new Emprunt(10, 1, "membre-2", DonneesEssai.Maintenant.AddDays(-1)));

        var resultat = await contexte.Service.ProlongerAsync(10, "membre-1", peutGererCatalogue: false);

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("emprunt-introuvable");
    }

    private static TestContexte CreerContexte()
    {
        var uow = new FakeUnitOfWork();
        var utilisateurs = new FakeUtilisateurRepository();
        var transactions = new FakeTransactionManager();
        var clock = new FakeClock(DonneesEssai.Maintenant);

        return new TestContexte(
            uow,
            utilisateurs,
            transactions,
            new EmpruntService(uow, utilisateurs, transactions, clock));
    }

    private sealed record TestContexte(
        FakeUnitOfWork Uow,
        FakeUtilisateurRepository Utilisateurs,
        FakeTransactionManager Transactions,
        EmpruntService Service);
}
