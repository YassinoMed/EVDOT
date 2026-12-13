namespace MediaLib.Application.Tests;

using MediaLib.Application.Services;
using MediaLib.Application.Tests.Fakes;
using MediaLib.Domain.Entities;
using MediaLib.Shared.Dto;
using Shouldly;
using Xunit;

public sealed class CategoriesCrudTests
{
    [Fact]
    public async Task CategorieListerAsyncTrieParLibelle()
    {
        var uow = new FakeUnitOfWork();
        uow.CategorieItems.Add(DonneesEssai.Categorie(1, "Roman"));
        uow.CategorieItems.Add(DonneesEssai.Categorie(2, "Histoire"));
        var service = new CategorieService(uow);

        var categories = await service.ListerAsync();

        categories.Count.ShouldBe(2);
        categories[0].Libelle.ShouldBe("Histoire");
        categories[1].Libelle.ShouldBe("Roman");
    }

    [Fact]
    public async Task CategorieObtenirAsyncSuccesEtIntrouvable()
    {
        var uow = new FakeUnitOfWork();
        uow.CategorieItems.Add(DonneesEssai.Categorie(1));
        var service = new CategorieService(uow);

        var succes = await service.ObtenirAsync(1);
        var introuvable = await service.ObtenirAsync(99);

        succes.EstSucces.ShouldBeTrue();
        succes.Valeur!.Libelle.ShouldBe("Science-fiction");
        introuvable.EstSucces.ShouldBeFalse();
        introuvable.Erreur!.Code.ShouldBe("categorie-introuvable");
    }

    [Fact]
    public async Task CategorieCreerAsyncNormaliseLeLibelle()
    {
        var uow = new FakeUnitOfWork();
        var service = new CategorieService(uow);

        var resultat = await service.CreerAsync(new CategorieCreer { Libelle = "  Jeunesse  " });

        resultat.EstSucces.ShouldBeTrue();
        resultat.Valeur!.Libelle.ShouldBe("Jeunesse");
        uow.CategorieItems.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task CategorieModifierAsyncMetAJourLeLibelle()
    {
        var uow = new FakeUnitOfWork();
        uow.CategorieItems.Add(DonneesEssai.Categorie(1));
        var service = new CategorieService(uow);

        var resultat = await service.ModifierAsync(1, new CategorieCreer { Libelle = "Polar" });

        resultat.EstSucces.ShouldBeTrue();
        uow.CategorieItems[0].Libelle.ShouldBe("Polar");
    }

    [Fact]
    public async Task CategorieModifierAsyncIntrouvableEstRefuse()
    {
        var uow = new FakeUnitOfWork();
        var service = new CategorieService(uow);

        var resultat = await service.ModifierAsync(99, new CategorieCreer { Libelle = "Polar" });

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("categorie-introuvable");
    }

    [Fact]
    public async Task CategorieSupprimerAsyncSuccesEtLieRefuse()
    {
        var uow = new FakeUnitOfWork();
        uow.CategorieItems.Add(DonneesEssai.Categorie(1));
        uow.CategorieItems.Add(DonneesEssai.Categorie(2, "Polar"));
        uow.LivreItems.Add(DonneesEssai.Livre(1, categorieId: 1));
        var service = new CategorieService(uow);

        var lie = await service.SupprimerAsync(1);
        var succes = await service.SupprimerAsync(2);

        lie.EstSucces.ShouldBeFalse();
        lie.Erreur!.Code.ShouldBe("element-lie");
        succes.EstSucces.ShouldBeTrue();
        uow.CategorieItems.ShouldHaveSingleItem();
        uow.CategorieItems[0].Id.ShouldBe(1);
    }
}
