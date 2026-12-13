namespace MediaLib.Application.Tests;

using MediaLib.Application.Services;
using MediaLib.Application.Tests.Fakes;
using MediaLib.Domain.Entities;
using Shouldly;
using Xunit;

public sealed class NotificationsCrudTests
{
    [Fact]
    public async Task NotificationMesNotificationsAsyncRenvoieLesNotificationsTriees()
    {
        var contexte = CreerContexte();
        contexte.Uow.NotificationItems.Add(CreerNotification(1, "membre-1", DonneesEssai.Maintenant));
        contexte.Uow.NotificationItems.Add(CreerNotification(
            2, "membre-1", DonneesEssai.Maintenant.AddMinutes(5)));

        var notifications = await contexte.Service.MesNotificationsAsync("membre-1", nonLuesSeulement: false, limite: 20);

        notifications.Count.ShouldBe(2);
        notifications[0].Id.ShouldBe(2);
        notifications[1].Id.ShouldBe(1);
    }

    [Fact]
    public async Task NotificationMesNotificationsAsyncFiltreLesNonLues()
    {
        var contexte = CreerContexte();
        var lue = CreerNotification(1, "membre-1", DonneesEssai.Maintenant);
        lue.MarquerLue(DonneesEssai.Maintenant);
        contexte.Uow.NotificationItems.Add(lue);
        contexte.Uow.NotificationItems.Add(CreerNotification(2, "membre-1", DonneesEssai.Maintenant));

        var nonLues = await contexte.Service.MesNotificationsAsync("membre-1", nonLuesSeulement: true, limite: 20);

        nonLues.Count.ShouldBe(1);
        nonLues[0].Id.ShouldBe(2);
    }

    [Fact]
    public async Task NotificationMesNotificationsAsyncLimiteInvalideRenvoieVide()
    {
        var contexte = CreerContexte();
        contexte.Uow.NotificationItems.Add(CreerNotification(1, "membre-1", DonneesEssai.Maintenant));

        var tropPetite = await contexte.Service.MesNotificationsAsync("membre-1", false, limite: 0);
        var tropGrande = await contexte.Service.MesNotificationsAsync("membre-1", false, limite: 101);

        tropPetite.ShouldBeEmpty();
        tropGrande.ShouldBeEmpty();
    }

    [Fact]
    public async Task NotificationCompteAsyncCompteLesNonLues()
    {
        var contexte = CreerContexte();
        contexte.Uow.NotificationItems.Add(CreerNotification(1, "membre-1", DonneesEssai.Maintenant));
        contexte.Uow.NotificationItems.Add(CreerNotification(2, "membre-1", DonneesEssai.Maintenant));
        var lue = CreerNotification(3, "membre-1", DonneesEssai.Maintenant);
        lue.MarquerLue(DonneesEssai.Maintenant);
        contexte.Uow.NotificationItems.Add(lue);

        var compte = await contexte.Service.CompterAsync("membre-1");

        compte.NonLues.ShouldBe(2);
        compte.Total.ShouldBe(3);
    }

    [Fact]
    public async Task NotificationMarquerLueAsyncSucces()
    {
        var contexte = CreerContexte();
        contexte.Uow.NotificationItems.Add(CreerNotification(1, "membre-1", DonneesEssai.Maintenant));

        var resultat = await contexte.Service.MarquerLueAsync(1, "membre-1");

        resultat.EstSucces.ShouldBeTrue();
        contexte.Uow.NotificationItems[0].EstLue.ShouldBeTrue();
    }

    [Fact]
    public async Task NotificationMarquerLueAsyncDAutruiRefuse()
    {
        var contexte = CreerContexte();
        contexte.Uow.NotificationItems.Add(CreerNotification(1, "membre-2", DonneesEssai.Maintenant));

        var resultat = await contexte.Service.MarquerLueAsync(1, "membre-1");

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("notification-introuvable");
        contexte.Uow.NotificationItems[0].EstLue.ShouldBeFalse();
    }

    [Fact]
    public async Task NotificationMarquerToutesLuesAsyncSucces()
    {
        var contexte = CreerContexte();
        contexte.Uow.NotificationItems.Add(CreerNotification(1, "membre-1", DonneesEssai.Maintenant));
        contexte.Uow.NotificationItems.Add(CreerNotification(2, "membre-1", DonneesEssai.Maintenant));
        contexte.Uow.NotificationItems.Add(CreerNotification(3, "membre-2", DonneesEssai.Maintenant));

        var resultat = await contexte.Service.MarquerToutesLuesAsync("membre-1");

        resultat.EstSucces.ShouldBeTrue();
        contexte.Uow.NotificationItems.Where(notification => notification.UtilisateurId == "membre-1")
            .ShouldAllBe(notification => notification.EstLue);
        contexte.Uow.NotificationItems.First(notification => notification.UtilisateurId == "membre-2")
            .EstLue.ShouldBeFalse();
    }

    private static Notification CreerNotification(int id, string utilisateurId, DateTimeOffset date) =>
        new(
            id,
            utilisateurId,
            TypeNotification.Systeme,
            $"Titre {id}",
            $"Message {id}",
            null,
            date);

    private static TestContexte CreerContexte()
    {
        var uow = new FakeUnitOfWork();
        var clock = new FakeClock(DonneesEssai.Maintenant);

        return new TestContexte(uow, new NotificationService(uow, clock));
    }

    private sealed record TestContexte(FakeUnitOfWork Uow, NotificationService Service);
}
