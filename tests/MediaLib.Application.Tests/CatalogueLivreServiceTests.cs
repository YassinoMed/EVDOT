namespace MediaLib.Application.Tests;

using MediaLib.Application.Services;
using MediaLib.Application.Tests.Fakes;
using MediaLib.Domain;
using MediaLib.Domain.Entities;
using MediaLib.Domain.ValueObjects;
using MediaLib.Shared.Dto;
using Shouldly;
using Xunit;

public sealed class CatalogueLivreServiceTests
{
    [Fact]
    public async Task ModifierAsyncTitreInvalideRetourneLErreurDuDomaine()
    {
        var contexte = CreerContexte();
        var livre = CreerLivre(1, nombreExemplaires: 3, nombreDisponibles: 3);
        contexte.UnitOfWork.LivreItems.Add(livre);

        var resultat = await contexte.Service.ModifierAsync(
            livre.Id,
            new LivreModifier
            {
                Titre = " ",
                Isbn = livre.Isbn.Valeur,
                NombreExemplaires = 3,
                AuteurId = 1,
                CategorieId = 1,
            });

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur.ShouldBe(ErreursMetier.ChampRequis("titre"));
    }

    [Fact]
    public async Task ModifierAsyncReductionStockSousEmpruntsActifsRetourneConflitEtConserveLeStock()
    {
        var contexte = CreerContexte();
        var livre = CreerLivre(1, nombreExemplaires: 3, nombreDisponibles: 1);
        contexte.UnitOfWork.LivreItems.Add(livre);
        contexte.UnitOfWork.EmpruntItems.Add(new Emprunt(1, livre.Id, "membre-1", contexte.Maintenant));
        contexte.UnitOfWork.EmpruntItems.Add(new Emprunt(2, livre.Id, "membre-2", contexte.Maintenant));

        var resultat = await contexte.Service.ModifierAsync(
            livre.Id,
            new LivreModifier
            {
                Titre = "Titre modifié",
                Isbn = livre.Isbn.Valeur,
                NombreExemplaires = 1,
                AuteurId = 1,
                CategorieId = 1,
            });

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur.ShouldBe(ErreurMetier.StockIncoherent);
        livre.NombreExemplaires.ShouldBe(3);
        livre.NombreDisponibles.ShouldBe(1);
    }

    [Fact]
    public async Task ModifierAsyncReductionStockEgaleAuxEmpruntsActifsResteCoherente()
    {
        var contexte = CreerContexte();
        var livre = CreerLivre(1, nombreExemplaires: 3, nombreDisponibles: 1);
        contexte.UnitOfWork.LivreItems.Add(livre);
        contexte.UnitOfWork.EmpruntItems.Add(new Emprunt(1, livre.Id, "membre-1", contexte.Maintenant));
        contexte.UnitOfWork.EmpruntItems.Add(new Emprunt(2, livre.Id, "membre-2", contexte.Maintenant));

        var resultat = await contexte.Service.ModifierAsync(
            livre.Id,
            new LivreModifier
            {
                Titre = "Titre modifié",
                Isbn = livre.Isbn.Valeur,
                NombreExemplaires = 2,
                AuteurId = 1,
                CategorieId = 1,
            });

        resultat.EstSucces.ShouldBeTrue();
        livre.NombreExemplaires.ShouldBe(2);
        livre.NombreDisponibles.ShouldBe(0);
    }

    [Fact]
    public async Task ModifierAsyncAugmentationStockPreserveEmpruntsEtAugmenteLesDisponibles()
    {
        var contexte = CreerContexte();
        var livre = CreerLivre(1, nombreExemplaires: 3, nombreDisponibles: 1);
        contexte.UnitOfWork.LivreItems.Add(livre);
        contexte.UnitOfWork.EmpruntItems.Add(new Emprunt(1, livre.Id, "membre-1", contexte.Maintenant));
        contexte.UnitOfWork.EmpruntItems.Add(new Emprunt(2, livre.Id, "membre-2", contexte.Maintenant));

        var resultat = await contexte.Service.ModifierAsync(
            livre.Id,
            new LivreModifier
            {
                Titre = "Titre modifié",
                Isbn = livre.Isbn.Valeur,
                NombreExemplaires = 4,
                AuteurId = 1,
                CategorieId = 1,
            });

        resultat.EstSucces.ShouldBeTrue();
        livre.NombreExemplaires.ShouldBe(4);
        livre.NombreDisponibles.ShouldBe(2);
    }

    [Fact]
    public async Task RechercherAsyncTriInconnuRetourneUnParametreInvalide()
    {
        var contexte = CreerContexte();

        var resultat = await contexte.Service.RechercherAsync(new LivreFiltre(Tri: "inconnu"));

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur.ShouldBe(ErreurMetier.ParametreInvalide);
    }

    private static TestContexte CreerContexte()
    {
        var maintenant = new DateTimeOffset(2026, 11, 25, 10, 0, 0, TimeSpan.Zero);
        var unitOfWork = new FakeUnitOfWork();
        unitOfWork.AuteurItems.Add(new Auteur(1, "Auteur", "Test", null));
        unitOfWork.CategorieItems.Add(new Categorie(1, "Science-fiction"));

        return new TestContexte(unitOfWork, maintenant);
    }

    private static Livre CreerLivre(int id, int nombreExemplaires, int nombreDisponibles) =>
        new(
            id,
            "Dune",
            Isbn.FromValue("9780000000001"),
            null,
            1965,
            nombreExemplaires,
            nombreDisponibles,
            null,
            1,
            1);

    private sealed record TestContexte(FakeUnitOfWork UnitOfWork, DateTimeOffset Maintenant)
    {
        public CatalogueLivreService Service { get; } = new(UnitOfWork);
    }
}
