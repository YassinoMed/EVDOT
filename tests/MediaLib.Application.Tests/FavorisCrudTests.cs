namespace MediaLib.Application.Tests;

using MediaLib.Application.Services;
using MediaLib.Application.Tests.Fakes;
using MediaLib.Domain.Entities;
using Shouldly;
using Xunit;

public sealed class FavorisCrudTests
{
    [Fact]
    public async Task FavoriAjouterAsyncSucces()
    {
        var contexte = CreerContexte();
        contexte.Uow.LivreItems.Add(DonneesEssai.Livre(1));

        var resultat = await contexte.Service.AjouterAsync("membre-1", 1);

        resultat.EstSucces.ShouldBeTrue();
        contexte.Uow.FavoriItems.ShouldHaveSingleItem();
        contexte.Uow.FavoriItems[0].LivreId.ShouldBe(1);
    }

    [Fact]
    public async Task FavoriAjouterAsyncEstIdempotent()
    {
        var contexte = CreerContexte();
        contexte.Uow.LivreItems.Add(DonneesEssai.Livre(1));

        await contexte.Service.AjouterAsync("membre-1", 1);
        var second = await contexte.Service.AjouterAsync("membre-1", 1);

        second.EstSucces.ShouldBeTrue();
        contexte.Uow.FavoriItems.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task FavoriAjouterAsyncLivreInconnuRefuse()
    {
        var contexte = CreerContexte();

        var resultat = await contexte.Service.AjouterAsync("membre-1", 99);

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("livre-introuvable");
    }

    [Fact]
    public async Task FavoriSupprimerAsyncSucces()
    {
        var contexte = CreerContexte();
        contexte.Uow.LivreItems.Add(DonneesEssai.Livre(1));
        await contexte.Service.AjouterAsync("membre-1", 1);

        var resultat = await contexte.Service.SupprimerAsync("membre-1", 1);

        resultat.EstSucces.ShouldBeTrue();
        contexte.Uow.FavoriItems.ShouldBeEmpty();
    }

    [Fact]
    public async Task FavoriSupprimerAsyncIntrouvableRefuse()
    {
        var contexte = CreerContexte();

        var resultat = await contexte.Service.SupprimerAsync("membre-1", 1);

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("favori-introuvable");
    }

    [Fact]
    public async Task FavoriMesFavorisAsyncMappeLeCatalogue()
    {
        var contexte = CreerContexte();
        contexte.Uow.AuteurItems.Add(DonneesEssai.Auteur());
        contexte.Uow.CategorieItems.Add(DonneesEssai.Categorie());
        contexte.Uow.LivreItems.Add(DonneesEssai.Livre(1));
        await contexte.Service.AjouterAsync("membre-1", 1);

        var favoris = await contexte.Service.MesFavorisAsync("membre-1");

        favoris.Count.ShouldBe(1);
        favoris[0].Titre.ShouldBe("Dune");
        favoris[0].AuteurNomComplet.ShouldBe("Frank Herbert");
        favoris[0].CategorieLibelle.ShouldBe("Science-fiction");
    }

    private static TestContexte CreerContexte()
    {
        var uow = new FakeUnitOfWork();
        var clock = new FakeClock(DonneesEssai.Maintenant);

        return new TestContexte(uow, new FavoriService(uow, clock));
    }

    private sealed record TestContexte(FakeUnitOfWork Uow, FavoriService Service);
}
