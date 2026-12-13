namespace MediaLib.Application.Tests;

using MediaLib.Application.Services;
using MediaLib.Application.Tests.Fakes;
using MediaLib.Domain.Entities;
using MediaLib.Shared.Dto;
using Shouldly;
using Xunit;

public sealed class AuteursCrudTests
{
    [Fact]
    public async Task AuteurListerAsyncTrieParNom()
    {
        var uow = new FakeUnitOfWork();
        uow.AuteurItems.Add(DonneesEssai.Auteur(1, "Zola", "Émile"));
        uow.AuteurItems.Add(DonneesEssai.Auteur(2, "Herbert", "Frank"));
        var service = new AuteurService(uow);

        var auteurs = await service.ListerAsync();

        auteurs.Count.ShouldBe(2);
        auteurs[0].Nom.ShouldBe("Herbert");
        auteurs[1].Nom.ShouldBe("Zola");
    }

    [Fact]
    public async Task AuteurObtenirAsyncSuccesEtIntrouvable()
    {
        var uow = new FakeUnitOfWork();
        uow.AuteurItems.Add(DonneesEssai.Auteur(1));
        var service = new AuteurService(uow);

        var succes = await service.ObtenirAsync(1);
        var introuvable = await service.ObtenirAsync(99);

        succes.EstSucces.ShouldBeTrue();
        succes.Valeur!.NomComplet.ShouldBe("Frank Herbert");
        introuvable.EstSucces.ShouldBeFalse();
        introuvable.Erreur!.Code.ShouldBe("auteur-introuvable");
    }

    [Fact]
    public async Task AuteurCreerAsyncNormaliseLesChamps()
    {
        var uow = new FakeUnitOfWork();
        var service = new AuteurService(uow);

        var resultat = await service.CreerAsync(new AuteurCreer
        {
            Nom = "  Herbert ",
            Prenom = " Frank ",
            Biographie = " Auteur de SF. ",
        });

        resultat.EstSucces.ShouldBeTrue();
        resultat.Valeur!.Nom.ShouldBe("Herbert");
        resultat.Valeur.Prenom.ShouldBe("Frank");
        resultat.Valeur.Biographie.ShouldBe("Auteur de SF.");
        uow.AuteurItems.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task AuteurModifierAsyncMetAJourLesChamps()
    {
        var uow = new FakeUnitOfWork();
        uow.AuteurItems.Add(DonneesEssai.Auteur(1));
        var service = new AuteurService(uow);

        var resultat = await service.ModifierAsync(1, new AuteurCreer
        {
            Nom = "Herbert-Anderson",
            Prenom = "Frank",
            Biographie = null,
        });

        resultat.EstSucces.ShouldBeTrue();
        uow.AuteurItems[0].Nom.ShouldBe("Herbert-Anderson");
        uow.AuteurItems[0].Biographie.ShouldBeNull();
    }

    [Fact]
    public async Task AuteurModifierAsyncIntrouvableEstRefuse()
    {
        var uow = new FakeUnitOfWork();
        var service = new AuteurService(uow);

        var resultat = await service.ModifierAsync(99, new AuteurCreer { Nom = "X", Prenom = "Y" });

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("auteur-introuvable");
    }

    [Fact]
    public async Task AuteurSupprimerAsyncSuccesEtLieRefuse()
    {
        var uow = new FakeUnitOfWork();
        uow.AuteurItems.Add(DonneesEssai.Auteur(1));
        uow.AuteurItems.Add(DonneesEssai.Auteur(2, "Austen", "Jane"));
        uow.LivreItems.Add(DonneesEssai.Livre(1, auteurId: 1));
        var service = new AuteurService(uow);

        var lie = await service.SupprimerAsync(1);
        var succes = await service.SupprimerAsync(2);

        lie.EstSucces.ShouldBeFalse();
        lie.Erreur!.Code.ShouldBe("element-lie");
        succes.EstSucces.ShouldBeTrue();
        uow.AuteurItems.ShouldHaveSingleItem();
        uow.AuteurItems[0].Id.ShouldBe(1);
    }
}
