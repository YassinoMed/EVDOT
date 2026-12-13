namespace MediaLib.Application.Tests;

using MediaLib.Application.Services;
using MediaLib.Application.Tests.Fakes;
using MediaLib.Domain;
using MediaLib.Domain.Entities;
using MediaLib.Shared.Dto;
using Shouldly;
using Xunit;

public sealed class LivresCrudTests
{
    [Fact]
    public async Task LivreCreerAsyncSuccesAjouteLeLivreAuCatalogue()
    {
        var uow = new FakeUnitOfWork();
        uow.AuteurItems.Add(DonneesEssai.Auteur());
        uow.CategorieItems.Add(DonneesEssai.Categorie());
        var service = new CatalogueLivreService(uow);

        var resultat = await service.CreerAsync(new LivreCreer
        {
            Titre = "Dune",
            Isbn = "978-0-00-000000-1",
            NombreExemplaires = 3,
            AuteurId = 1,
            CategorieId = 1,
        });

        resultat.EstSucces.ShouldBeTrue();
        resultat.Valeur!.Titre.ShouldBe("Dune");
        resultat.Valeur.Isbn.ShouldBe("9780000000001");
        uow.LivreItems.ShouldHaveSingleItem();
        uow.LivreItems[0].NombreDisponibles.ShouldBe(3);
    }

    [Fact]
    public async Task LivreCreerAsyncIsbnInvalideEstRefuse()
    {
        var uow = new FakeUnitOfWork();
        uow.AuteurItems.Add(DonneesEssai.Auteur());
        uow.CategorieItems.Add(DonneesEssai.Categorie());
        var service = new CatalogueLivreService(uow);

        var resultat = await service.CreerAsync(new LivreCreer
        {
            Titre = "Dune",
            Isbn = "123",
            NombreExemplaires = 1,
            AuteurId = 1,
            CategorieId = 1,
        });

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBeOneOf("isbn-requis", "isbn-invalide");
        uow.LivreItems.ShouldBeEmpty();
    }

    [Fact]
    public async Task LivreCreerAsyncIsbnDupliqueEstRefuse()
    {
        var uow = new FakeUnitOfWork();
        uow.AuteurItems.Add(DonneesEssai.Auteur());
        uow.CategorieItems.Add(DonneesEssai.Categorie());
        uow.LivreItems.Add(DonneesEssai.Livre(1, isbn: "9780000000001"));
        var service = new CatalogueLivreService(uow);

        var resultat = await service.CreerAsync(new LivreCreer
        {
            Titre = "Dune Messiah",
            Isbn = "9780000000001",
            NombreExemplaires = 1,
            AuteurId = 1,
            CategorieId = 1,
        });

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("isbn-duplique");
        uow.LivreItems.Count.ShouldBe(1);
    }

    [Fact]
    public async Task LivreCreerAsyncAuteurInconnuEstRefuse()
    {
        var uow = new FakeUnitOfWork();
        uow.CategorieItems.Add(DonneesEssai.Categorie());
        var service = new CatalogueLivreService(uow);

        var resultat = await service.CreerAsync(new LivreCreer
        {
            Titre = "Dune",
            Isbn = "9780000000009",
            AuteurId = 99,
            CategorieId = 1,
        });

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("auteur-introuvable");
    }

    [Fact]
    public async Task LivreCreerAsyncCategorieInconnueEstRefuse()
    {
        var uow = new FakeUnitOfWork();
        uow.AuteurItems.Add(DonneesEssai.Auteur());
        var service = new CatalogueLivreService(uow);

        var resultat = await service.CreerAsync(new LivreCreer
        {
            Titre = "Dune",
            Isbn = "9780000000009",
            AuteurId = 1,
            CategorieId = 99,
        });

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("categorie-introuvable");
    }

    [Fact]
    public async Task LivreObtenirAsyncRenvoieLeDetail()
    {
        var uow = new FakeUnitOfWork();
        uow.AuteurItems.Add(DonneesEssai.Auteur());
        uow.CategorieItems.Add(DonneesEssai.Categorie());
        uow.LivreItems.Add(DonneesEssai.Livre(1));
        var service = new CatalogueLivreService(uow);

        var resultat = await service.ObtenirAsync(1);

        resultat.EstSucces.ShouldBeTrue();
        resultat.Valeur!.AuteurNomComplet.ShouldBe("Frank Herbert");
        resultat.Valeur.CategorieLibelle.ShouldBe("Science-fiction");
    }

    [Fact]
    public async Task LivreObtenirAsyncInconnuRenvoieLErreur()
    {
        var uow = new FakeUnitOfWork();
        var service = new CatalogueLivreService(uow);

        var resultat = await service.ObtenirAsync(42);

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("livre-introuvable");
    }

    [Fact]
    public async Task LivreRechercherAsyncFiltreParTitreEtPage()
    {
        var uow = new FakeUnitOfWork();
        uow.AuteurItems.Add(DonneesEssai.Auteur());
        uow.CategorieItems.Add(DonneesEssai.Categorie());
        uow.LivreItems.Add(DonneesEssai.Livre(1, titre: "Dune"));
        uow.LivreItems.Add(DonneesEssai.Livre(2, titre: "Retour sur Dune", isbn: "9780000000002"));
        uow.LivreItems.Add(DonneesEssai.Livre(3, titre: "Fondation", isbn: "9780000000003"));
        var service = new CatalogueLivreService(uow);

        var resultat = await service.RechercherAsync(new LivreFiltre(Titre: "dune", Page: 1, Taille: 1));

        resultat.EstSucces.ShouldBeTrue();
        resultat.Valeur!.Total.ShouldBe(2);
        resultat.Valeur.Items.ShouldHaveSingleItem();
        resultat.Valeur.Items[0].Titre.ShouldBe("Dune");
    }

    [Fact]
    public async Task LivreModifierAsyncMetAJourLeTitre()
    {
        var uow = new FakeUnitOfWork();
        uow.AuteurItems.Add(DonneesEssai.Auteur());
        uow.CategorieItems.Add(DonneesEssai.Categorie());
        uow.LivreItems.Add(DonneesEssai.Livre(1, titre: "Dune"));
        var service = new CatalogueLivreService(uow);

        var resultat = await service.ModifierAsync(1, new LivreModifier
        {
            Titre = "Dune (édition révisée)",
            Isbn = "9780000000001",
            NombreExemplaires = 3,
            AuteurId = 1,
            CategorieId = 1,
        });

        resultat.EstSucces.ShouldBeTrue();
        uow.LivreItems[0].Titre.ShouldBe("Dune (édition révisée)");
    }

    [Fact]
    public async Task LivreSupprimerAsyncRetireLeLivre()
    {
        var uow = new FakeUnitOfWork();
        uow.LivreItems.Add(DonneesEssai.Livre(1));
        var service = new CatalogueLivreService(uow);

        var resultat = await service.SupprimerAsync(1);

        resultat.EstSucces.ShouldBeTrue();
        uow.LivreItems.ShouldBeEmpty();
    }

    [Fact]
    public async Task LivreSupprimerAsyncLivreLieEstRefuse()
    {
        var uow = new FakeUnitOfWork();
        uow.LivreItems.Add(DonneesEssai.Livre(1, nombreExemplaires: 1, nombreDisponibles: 0));
        uow.EmpruntItems.Add(new Emprunt(10, 1, "membre-1", DonneesEssai.Maintenant.AddDays(-1)));
        var service = new CatalogueLivreService(uow);

        var resultat = await service.SupprimerAsync(1);

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("livre-lie");
        uow.LivreItems.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task LivreSupprimerAsyncIntrouvableEstRefuse()
    {
        var uow = new FakeUnitOfWork();
        var service = new CatalogueLivreService(uow);

        var resultat = await service.SupprimerAsync(99);

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("livre-introuvable");
    }
}
