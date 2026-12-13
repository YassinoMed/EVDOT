namespace MediaLib.Application.Tests;

using MediaLib.Application.Services;
using MediaLib.Application.Tests.Fakes;
using MediaLib.Domain.Entities;
using MediaLib.Shared.Dto;
using Shouldly;
using Xunit;

public sealed class ExemplairesCrudTests
{
    [Fact]
    public async Task ExemplaireCreerAsyncIncrementeLeStock()
    {
        var contexte = CreerContexte();
        contexte.Uow.LivreItems.Add(DonneesEssai.Livre(1, nombreExemplaires: 3, nombreDisponibles: 3));

        var resultat = await contexte.Service.CreerAsync(1, new ExemplaireCreer
        {
            CodeBarres = " LIV-000001-A ",
            Emplacement = " Rayon A ",
        });

        resultat.EstSucces.ShouldBeTrue();
        resultat.Valeur!.CodeBarres.ShouldBe("LIV-000001-A");
        resultat.Valeur.Emplacement.ShouldBe("Rayon A");
        contexte.Uow.LivreItems[0].NombreExemplaires.ShouldBe(4);
        contexte.Uow.LivreItems[0].NombreDisponibles.ShouldBe(4);
    }

    [Fact]
    public async Task ExemplaireCreerAsyncCodeDupliqueRefuse()
    {
        var contexte = CreerContexte();
        contexte.Uow.LivreItems.Add(DonneesEssai.Livre(1, nombreExemplaires: 3, nombreDisponibles: 3));
        await contexte.Service.CreerAsync(1, new ExemplaireCreer { CodeBarres = "LIV-000001-A" });

        var second = await contexte.Service.CreerAsync(1, new ExemplaireCreer { CodeBarres = "LIV-000001-A" });

        second.EstSucces.ShouldBeFalse();
        second.Erreur!.Code.ShouldBe("exemplaire-code-duplique");
    }

    [Fact]
    public async Task ExemplaireCreerAsyncLivreInconnuRefuse()
    {
        var contexte = CreerContexte();

        var resultat = await contexte.Service.CreerAsync(99, new ExemplaireCreer { CodeBarres = "LIV-999" });

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("livre-introuvable");
    }

    [Fact]
    public async Task ExemplaireModifierAsyncPerduAjusteLeStock()
    {
        var contexte = CreerContexte();
        contexte.Uow.LivreItems.Add(DonneesEssai.Livre(1, nombreExemplaires: 3, nombreDisponibles: 3));
        contexte.Uow.ExemplaireItems.Add(
            new Exemplaire(1, 1, "LIV-000001-A", EtatExemplaire.Disponible, "Rayon A", DonneesEssai.Maintenant));

        var resultat = await contexte.Service.ModifierAsync(
            1, 1, new ExemplaireModifier { Etat = "Perdu", Emplacement = null });

        resultat.EstSucces.ShouldBeTrue();
        resultat.Valeur!.Etat.ShouldBe("Perdu");
        contexte.Uow.LivreItems[0].NombreExemplaires.ShouldBe(2);
        contexte.Uow.LivreItems[0].NombreDisponibles.ShouldBe(2);
    }

    [Fact]
    public async Task ExemplaireModifierAsyncPerduDepuisEmprunteAjusteLeTotalSeul()
    {
        var contexte = CreerContexte();
        contexte.Uow.LivreItems.Add(DonneesEssai.Livre(1, nombreExemplaires: 3, nombreDisponibles: 2));
        contexte.Uow.ExemplaireItems.Add(
            new Exemplaire(1, 1, "LIV-000001-A", EtatExemplaire.Emprunte, null, DonneesEssai.Maintenant));

        var resultat = await contexte.Service.ModifierAsync(
            1, 1, new ExemplaireModifier { Etat = "Perdu" });

        resultat.EstSucces.ShouldBeTrue();
        contexte.Uow.LivreItems[0].NombreExemplaires.ShouldBe(2);
        contexte.Uow.LivreItems[0].NombreDisponibles.ShouldBe(2);
    }

    [Fact]
    public async Task ExemplaireModifierAsyncEmplacementSeulement()
    {
        var contexte = CreerContexte();
        contexte.Uow.LivreItems.Add(DonneesEssai.Livre(1, nombreExemplaires: 3, nombreDisponibles: 3));
        contexte.Uow.ExemplaireItems.Add(
            new Exemplaire(1, 1, "LIV-000001-A", EtatExemplaire.Disponible, "Rayon A", DonneesEssai.Maintenant));

        var resultat = await contexte.Service.ModifierAsync(
            1, 1, new ExemplaireModifier { Emplacement = "Rayon C" });

        resultat.EstSucces.ShouldBeTrue();
        resultat.Valeur!.Emplacement.ShouldBe("Rayon C");
        resultat.Valeur.Etat.ShouldBe("Disponible");
        contexte.Uow.LivreItems[0].NombreExemplaires.ShouldBe(3);
    }

    [Fact]
    public async Task ExemplaireModifierAsyncEtatInconnuRefuse()
    {
        var contexte = CreerContexte();
        contexte.Uow.LivreItems.Add(DonneesEssai.Livre(1, nombreExemplaires: 3, nombreDisponibles: 3));
        contexte.Uow.ExemplaireItems.Add(
            new Exemplaire(1, 1, "LIV-000001-A", EtatExemplaire.Disponible, null, DonneesEssai.Maintenant));

        var resultat = await contexte.Service.ModifierAsync(
            1, 1, new ExemplaireModifier { Etat = "Cassee" });

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("exemplaire-etat-invalide");
    }

    [Fact]
    public async Task ExemplaireSupprimerAsyncDisponibleDecrementeLeStock()
    {
        var contexte = CreerContexte();
        contexte.Uow.LivreItems.Add(DonneesEssai.Livre(1, nombreExemplaires: 3, nombreDisponibles: 3));
        contexte.Uow.ExemplaireItems.Add(
            new Exemplaire(1, 1, "LIV-000001-A", EtatExemplaire.Disponible, null, DonneesEssai.Maintenant));

        var resultat = await contexte.Service.SupprimerAsync(1, 1);

        resultat.EstSucces.ShouldBeTrue();
        contexte.Uow.ExemplaireItems.ShouldBeEmpty();
        contexte.Uow.LivreItems[0].NombreExemplaires.ShouldBe(2);
        contexte.Uow.LivreItems[0].NombreDisponibles.ShouldBe(2);
    }

    [Fact]
    public async Task ExemplaireSupprimerAsyncEmprunteRefuse()
    {
        var contexte = CreerContexte();
        contexte.Uow.LivreItems.Add(DonneesEssai.Livre(1, nombreExemplaires: 3, nombreDisponibles: 2));
        contexte.Uow.ExemplaireItems.Add(
            new Exemplaire(1, 1, "LIV-000001-A", EtatExemplaire.Emprunte, null, DonneesEssai.Maintenant));

        var resultat = await contexte.Service.SupprimerAsync(1, 1);

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("exemplaire-emprunte");
        contexte.Uow.ExemplaireItems.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task ExemplaireSupprimerAsyncDernierExemplaireRefuse()
    {
        var contexte = CreerContexte();
        contexte.Uow.LivreItems.Add(DonneesEssai.Livre(1, nombreExemplaires: 1, nombreDisponibles: 1));
        contexte.Uow.ExemplaireItems.Add(
            new Exemplaire(1, 1, "LIV-000001-A", EtatExemplaire.Disponible, null, DonneesEssai.Maintenant));

        var resultat = await contexte.Service.SupprimerAsync(1, 1);

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("exemplaires-invalide");
        contexte.Uow.ExemplaireItems.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task ExemplaireParLivreAsyncLivreInconnuRefuse()
    {
        var contexte = CreerContexte();

        var resultat = await contexte.Service.ParLivreAsync(99);

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("livre-introuvable");
    }

    private static TestContexte CreerContexte()
    {
        var uow = new FakeUnitOfWork();
        var clock = new FakeClock(DonneesEssai.Maintenant);

        return new TestContexte(uow, new ExemplaireService(uow, clock));
    }

    private sealed record TestContexte(FakeUnitOfWork Uow, ExemplaireService Service);
}
