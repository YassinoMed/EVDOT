namespace MediaLib.Application.Tests;

using MediaLib.Application.Services;
using MediaLib.Application.Tests.Fakes;
using MediaLib.Domain.Entities;
using Shouldly;
using Xunit;

public sealed class AmendesCrudTests
{
    [Fact]
    public async Task AmendeMesAmendesAsyncListeLesAmendes()
    {
        var contexte = CreerContexte();
        contexte.Uow.LivreItems.Add(DonneesEssai.Livre(1));
        contexte.Uow.EmpruntItems.Add(new Emprunt(10, 1, "membre-1", DonneesEssai.Maintenant.AddDays(-25)));
        contexte.Uow.AmendeItems.Add(
            new Amende(1, 10, "membre-1", 100, "Retard de 2 jour(s).", DonneesEssai.Maintenant));

        var amendes = await contexte.Service.MesAmendesAsync("membre-1");

        amendes.Count.ShouldBe(1);
        amendes[0].Montant.ShouldBe(1.00m);
        amendes[0].LivreTitre.ShouldBe("Dune");
        amendes[0].Statut.ShouldBe("Impayee");
    }

    [Fact]
    public async Task AmendeListerAsyncInclutLEmailDuMembre()
    {
        var contexte = CreerContexte();
        contexte.Utilisateurs.Ajouter(DonneesEssai.Utilisateur());
        contexte.Uow.AmendeItems.Add(
            new Amende(1, 10, "membre-1", 150, "Retard", DonneesEssai.Maintenant));

        var amendes = await contexte.Service.ListerAsync();

        amendes.Count.ShouldBe(1);
        amendes[0].UtilisateurEmail.ShouldBe("membre-1@exemple.test");
    }

    [Fact]
    public async Task AmendePayerAsyncSucces()
    {
        var contexte = CreerContexte();
        contexte.Uow.AmendeItems.Add(
            new Amende(1, 10, "membre-1", 150, "Retard", DonneesEssai.Maintenant));

        var resultat = await contexte.Service.PayerAsync(1, "membre-1");

        resultat.EstSucces.ShouldBeTrue();
        contexte.Uow.AmendeItems[0].Statut.ShouldBe(StatutAmende.Payee);
        contexte.Uow.AmendeItems[0].DatePaiement.ShouldNotBeNull();
    }

    [Fact]
    public async Task AmendePayerAsyncDAutruiRefuse()
    {
        var contexte = CreerContexte();
        contexte.Uow.AmendeItems.Add(
            new Amende(1, 10, "membre-2", 150, "Retard", DonneesEssai.Maintenant));

        var resultat = await contexte.Service.PayerAsync(1, "membre-1");

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("amende-introuvable");
        contexte.Uow.AmendeItems[0].Statut.ShouldBe(StatutAmende.Impayee);
    }

    [Fact]
    public async Task AmendePayerAsyncDejaPayeeRefuse()
    {
        var contexte = CreerContexte();
        contexte.Uow.AmendeItems.Add(
            new Amende(1, 10, "membre-1", 150, "Retard", DonneesEssai.Maintenant));
        await contexte.Service.PayerAsync(1, "membre-1");

        var second = await contexte.Service.PayerAsync(1, "membre-1");

        second.EstSucces.ShouldBeFalse();
        second.Erreur!.Code.ShouldBe("amende-deja-payee");
    }

    [Fact]
    public async Task AmendePayerAsyncIntrouvableRefuse()
    {
        var contexte = CreerContexte();

        var resultat = await contexte.Service.PayerAsync(99, "membre-1");

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("amende-introuvable");
    }

    [Fact]
    public async Task AmendeAnnulerAsyncSucces()
    {
        var contexte = CreerContexte();
        contexte.Uow.AmendeItems.Add(
            new Amende(1, 10, "membre-1", 150, "Retard", DonneesEssai.Maintenant));

        var resultat = await contexte.Service.AnnulerAsync(1);

        resultat.EstSucces.ShouldBeTrue();
        contexte.Uow.AmendeItems[0].Statut.ShouldBe(StatutAmende.Annulee);
    }

    [Fact]
    public async Task AmendeAnnulerAsyncPayeeRefuse()
    {
        var contexte = CreerContexte();
        contexte.Uow.AmendeItems.Add(
            new Amende(1, 10, "membre-1", 150, "Retard", DonneesEssai.Maintenant));
        await contexte.Service.PayerAsync(1, "membre-1");

        var resultat = await contexte.Service.AnnulerAsync(1);

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("amende-deja-payee");
    }

    private static TestContexte CreerContexte()
    {
        var uow = new FakeUnitOfWork();
        var utilisateurs = new FakeUtilisateurRepository();
        var clock = new FakeClock(DonneesEssai.Maintenant);

        return new TestContexte(uow, utilisateurs, new AmendeService(uow, utilisateurs, clock));
    }

    private sealed record TestContexte(
        FakeUnitOfWork Uow,
        FakeUtilisateurRepository Utilisateurs,
        AmendeService Service);
}
