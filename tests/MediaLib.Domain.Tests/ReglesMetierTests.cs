namespace MediaLib.Domain.Tests;

using MediaLib.Domain;
using MediaLib.Domain.Entities;
using MediaLib.Domain.ValueObjects;
using Shouldly;
using Xunit;

public sealed class ReglesMetierTests
{
    [Fact]
    public void RegleR2UnLivreSansExemplaireDisponibleRefuseLEmprunt()
    {
        var livre = CreerLivre(nombreDisponibles: 0);

        var resultat = livre.Emprunter();

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur.ShouldBe(ErreurMetier.PlusDExemplairesDisponibles);
        livre.NombreDisponibles.ShouldBe(0);
    }

    [Fact]
    public void RegleR2UnEmpruntRetireUnExemplaireDisponible()
    {
        var livre = CreerLivre(nombreDisponibles: 2);

        var resultat = livre.Emprunter();

        resultat.EstSucces.ShouldBeTrue();
        livre.NombreDisponibles.ShouldBe(1);
    }

    [Fact]
    public void RegleR3LaDateDeRetourPrevueEstExactementAvingtEtUnJoursApresLEmprunt()
    {
        var dateEmprunt = new DateTimeOffset(2026, 11, 24, 10, 15, 0, TimeSpan.Zero);

        var emprunt = new Emprunt(1, 10, "membre-1", dateEmprunt);

        emprunt.DateRetourPrevue.ShouldBe(dateEmprunt.AddDays(21));
    }

    [Fact]
    public void RegleR6LeNombreDisponibleNeDoitPasDepasserLeNombreDExemplaires()
    {
        var action = () => new Livre(
            1,
            "Titre",
            Isbn.FromValue("9782070408508"),
            null,
            1943,
            nombreExemplaires: 2,
            nombreDisponibles: 3,
            null,
            1,
            1);

        action.ShouldThrow<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void RegleR6LeNombreDisponibleNeDoitPasEtreNegatif()
    {
        var action = () => new Livre(
            1,
            "Titre",
            Isbn.FromValue("9782070408508"),
            null,
            1943,
            nombreExemplaires: 2,
            nombreDisponibles: -1,
            null,
            1,
            1);

        action.ShouldThrow<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void RegleR7UnSecondRetourEstRefuseApresLePremierRetour()
    {
        var emprunt = new Emprunt(1, 10, "membre-1", DateTimeOffset.UtcNow);

        var premier = emprunt.Retourner(DateTimeOffset.UtcNow);
        var second = emprunt.Retourner(DateTimeOffset.UtcNow.AddMinutes(1));

        premier.EstSucces.ShouldBeTrue();
        second.EstSucces.ShouldBeFalse();
        second.Erreur.ShouldBe(ErreurMetier.DejaRendu);
    }

    [Fact]
    public void RegleR8UnEmpruntNEstPasEnRetardAvantLEcheance()
    {
        var dateEmprunt = new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero);
        var emprunt = new Emprunt(1, 10, "membre-1", dateEmprunt);

        emprunt.EnRetard(emprunt.DateRetourPrevue).ShouldBeFalse();
    }

    [Fact]
    public void RegleR8UnEmpruntEstEnRetardApresLEcheance()
    {
        var dateEmprunt = new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero);
        var emprunt = new Emprunt(1, 10, "membre-1", dateEmprunt);

        emprunt.EnRetard(emprunt.DateRetourPrevue.AddSeconds(1)).ShouldBeTrue();
    }

    [Fact]
    public void RegleR4UnISBNEstNormaliseAvantSonEnregistrement()
    {
        var resultat = Isbn.Creer("978-2-07-040850-8");

        resultat.EstSucces.ShouldBeTrue();
        resultat.Valeur!.Valeur.ShouldBe("9782070408508");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("123")]
    [InlineData("97820704085A8")]
    public void RegleR4UnISBNInvalideEstRefuse(string? isbn)
    {
        var resultat = Isbn.Creer(isbn);

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBeOneOf(ErreurMetier.IsbnRequis.Code, ErreurMetier.IsbnFormatInvalide.Code);
    }

    private static Livre CreerLivre(int nombreDisponibles) => new(
        1,
        "Le Petit Prince",
        Isbn.FromValue("9782070408508"),
        null,
        1943,
        nombreExemplaires: 3,
        nombreDisponibles,
        null,
        1,
        1);
}
