namespace MediaLib.Application.Tests;

using MediaLib.Application.Services;
using MediaLib.Application.Tests.Fakes;
using MediaLib.Domain;
using MediaLib.Domain.Entities;
using MediaLib.Domain.ValueObjects;
using MediaLib.Shared.Dto;
using Shouldly;
using Xunit;

public sealed class EmpruntServiceTests
{
    [Fact]
    public async Task EmprunterAsyncCompteVerrouilleRetourneIdentifiantsInvalidesGeneriques()
    {
        var contexte = CreerContexte();
        var utilisateur = CreerUtilisateur("membre-1");
        utilisateur = new Utilisateur(
            utilisateur.Id,
            utilisateur.Email,
            utilisateur.Nom,
            utilisateur.Prenom,
            utilisateur.DateInscription,
            actif: true,
            lockoutEnd: contexte.Maintenant.AddMinutes(5));
        contexte.Utilisateurs.Ajouter(utilisateur);
        contexte.UnitOfWork.LivreItems.Add(CreerLivre());

        var resultat = await contexte.Service.EmprunterAsync(
            utilisateur.Id,
            new EmpruntCreer { LivreId = 1 });

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("identifiants-invalides");
        resultat.Erreur.StatutHttp.ShouldBe(401);
    }

    [Fact]
    public async Task EmprunterAsyncCompteDesactiveRetourneIdentifiantsInvalidesGeneriques()
    {
        var contexte = CreerContexte();
        var utilisateur = new Utilisateur(
            "membre-1",
            "membre@example.test",
            "Membre",
            "Test",
            contexte.Maintenant,
            actif: false);
        contexte.Utilisateurs.Ajouter(utilisateur);
        contexte.UnitOfWork.LivreItems.Add(CreerLivre());

        var resultat = await contexte.Service.EmprunterAsync(
            utilisateur.Id,
            new EmpruntCreer { LivreId = 1 });

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("identifiants-invalides");
        resultat.Erreur.StatutHttp.ShouldBe(401);
    }

    [Fact]
    public async Task EmprunterAsyncLimiteR1UtiliseUneTransactionSerializable()
    {
        var contexte = CreerContexte();
        var utilisateur = CreerUtilisateur("membre-1");
        contexte.Utilisateurs.Ajouter(utilisateur);
        contexte.UnitOfWork.LivreItems.Add(CreerLivre());

        var resultat = await contexte.Service.EmprunterAsync(
            utilisateur.Id,
            new EmpruntCreer { LivreId = 1 });

        resultat.EstSucces.ShouldBeTrue();
        contexte.Transactions.BeginSerializableCount.ShouldBe(1);
        contexte.Transactions.CommitCount.ShouldBe(1);
    }

    [Fact]
    public async Task EmprunterAsyncCinqEmpruntsEnCoursRetourneLaLimiteR1()
    {
        var contexte = CreerContexte();
        var utilisateur = CreerUtilisateur("membre-1");
        contexte.Utilisateurs.Ajouter(utilisateur);
        contexte.UnitOfWork.LivreItems.Add(CreerLivre());
        for (var index = 1; index <= 5; index++)
        {
            contexte.UnitOfWork.EmpruntItems.Add(
                new Emprunt(index, index, utilisateur.Id, contexte.Maintenant.AddDays(-index)));
        }

        var resultat = await contexte.Service.EmprunterAsync(
            utilisateur.Id,
            new EmpruntCreer { LivreId = 1 });

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur.ShouldBe(ErreurMetier.LimiteEmpruntsAtteinte);
    }

    [Fact]
    public async Task RetournerAsyncEmpruntDUnAutreMembreRetourneIntrouvable()
    {
        var contexte = CreerContexte();
        var livre = CreerLivre(nombreDisponibles: 0);
        var emprunt = new Emprunt(10, livre.Id, "membre-2", contexte.Maintenant.AddDays(-1));
        contexte.UnitOfWork.LivreItems.Add(livre);
        contexte.UnitOfWork.EmpruntItems.Add(emprunt);

        var resultat = await contexte.Service.RetournerAsync(
            emprunt.Id,
            "membre-1",
            peutGererCatalogue: false);

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur.ShouldBe(ErreurMetier.EmpruntIntrouvable);
        livre.NombreDisponibles.ShouldBe(0);
    }

    [Fact]
    public async Task RetournerAsyncEmpruntPropreIncrementeLeStockDisponible()
    {
        var contexte = CreerContexte();
        var livre = CreerLivre(nombreDisponibles: 0);
        var emprunt = new Emprunt(10, livre.Id, "membre-1", contexte.Maintenant.AddDays(-1));
        contexte.UnitOfWork.LivreItems.Add(livre);
        contexte.UnitOfWork.EmpruntItems.Add(emprunt);

        var resultat = await contexte.Service.RetournerAsync(
            emprunt.Id,
            "membre-1",
            peutGererCatalogue: false);

        resultat.EstSucces.ShouldBeTrue();
        livre.NombreDisponibles.ShouldBe(1);
        emprunt.DateRetourEffective.ShouldBe(contexte.Maintenant);
    }

    private static TestContexte CreerContexte()
    {
        var maintenant = new DateTimeOffset(2026, 11, 25, 10, 0, 0, TimeSpan.Zero);
        var unitOfWork = new FakeUnitOfWork();
        var utilisateurs = new FakeUtilisateurRepository();
        var transactions = new FakeTransactionManager();
        var clock = new FakeClock(maintenant);

        return new TestContexte(
            unitOfWork,
            utilisateurs,
            transactions,
            clock,
            maintenant,
            new EmpruntService(unitOfWork, utilisateurs, transactions, clock));
    }

    private static Utilisateur CreerUtilisateur(string id) =>
        new(id, $"{id}@example.test", "Membre", "Test", new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));

    private static Livre CreerLivre(int nombreDisponibles = 1) =>
        new(
            1,
            "Dune",
            Isbn.FromValue("9780000000001"),
            null,
            1965,
            1,
            nombreDisponibles,
            null,
            1,
            1);

    private sealed record TestContexte(
        FakeUnitOfWork UnitOfWork,
        FakeUtilisateurRepository Utilisateurs,
        FakeTransactionManager Transactions,
        FakeClock Clock,
        DateTimeOffset Maintenant,
        EmpruntService Service);
}
