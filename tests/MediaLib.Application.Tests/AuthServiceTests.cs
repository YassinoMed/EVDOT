namespace MediaLib.Application.Tests;

using MediaLib.Application.Services;
using MediaLib.Application.Tests.Fakes;
using MediaLib.Domain;
using MediaLib.Domain.Entities;
using MediaLib.Shared.Constants;
using MediaLib.Shared.Dto;
using Shouldly;
using Xunit;

public sealed class AuthServiceTests
{
    [Fact]
    public async Task ConnecterAsyncCompteVerrouilleRetourneIdentifiantsInvalidesGeneriques()
    {
        var contexte = CreerContexte();
        var utilisateur = new Utilisateur(
            "membre-1",
            "membre@example.test",
            "Membre",
            "Test",
            contexte.Maintenant,
            actif: true,
            lockoutEnd: contexte.Maintenant.AddMinutes(5));
        contexte.Utilisateurs.Ajouter(utilisateur, "MotDePasse1");

        var resultat = await contexte.Service.ConnecterAsync(new ConnexionRequest
        {
            Email = utilisateur.Email,
            MotDePasse = "MotDePasse1",
        });

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur.ShouldBe(ErreurMetier.IdentifiantsInvalides);
    }

    [Fact]
    public async Task RafraichirAsyncReutilisationDuJetonConsommeRevoqueLaFamilleEntiere()
    {
        var contexte = CreerContexte();
        var utilisateur = new Utilisateur(
            "membre-1",
            "membre@example.test",
            "Membre",
            "Test",
            contexte.Maintenant);
        contexte.Utilisateurs.Ajouter(utilisateur, "MotDePasse1");
        contexte.Utilisateurs.DefinirRoles(utilisateur.Id, Roles.Membre);

        var connexion = await contexte.Service.ConnecterAsync(new ConnexionRequest
        {
            Email = utilisateur.Email,
            MotDePasse = "MotDePasse1",
        });
        connexion.EstSucces.ShouldBeTrue();
        var premierRefresh = connexion.Valeur!.RefreshToken;

        var rotation = await contexte.Service.RafraichirAsync(premierRefresh);
        rotation.EstSucces.ShouldBeTrue();
        rotation.Valeur!.RefreshToken.ShouldNotBe(premierRefresh);

        var reutilisation = await contexte.Service.RafraichirAsync(premierRefresh);

        reutilisation.EstSucces.ShouldBeFalse();
        reutilisation.Erreur.ShouldBe(ErreurMetier.JetonInvalide);
        contexte.RefreshTokens.Jetons.ShouldAllBe(jeton => jeton.Revoque != null);
    }

    [Fact]
    public async Task RafraichirAsyncCompteDesactiveRevoqueLaFamilleEtRefuseLaRotation()
    {
        var contexte = CreerContexte();
        var utilisateur = new Utilisateur(
            "membre-1",
            "membre@example.test",
            "Membre",
            "Test",
            contexte.Maintenant);
        contexte.Utilisateurs.Ajouter(utilisateur, "MotDePasse1");
        contexte.Utilisateurs.DefinirRoles(utilisateur.Id, Roles.Membre);

        var connexion = await contexte.Service.ConnecterAsync(new ConnexionRequest
        {
            Email = utilisateur.Email,
            MotDePasse = "MotDePasse1",
        });
        connexion.EstSucces.ShouldBeTrue();
        utilisateur.Desactiver();

        var resultat = await contexte.Service.RafraichirAsync(connexion.Valeur!.RefreshToken);

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur.ShouldBe(ErreurMetier.JetonInvalide);
        contexte.RefreshTokens.Jetons.ShouldAllBe(jeton => jeton.Revoque != null);
    }

    [Fact]
    public async Task InscrireAsyncNouveauMembreAttribueLeRoleMembre()
    {
        var contexte = CreerContexte();

        var resultat = await contexte.Service.InscrireAsync(new InscriptionRequest
        {
            Email = "Nouveau@example.test",
            MotDePasse = "MotDePasse1",
            Nom = "Membre",
            Prenom = "Test",
        });

        resultat.EstSucces.ShouldBeTrue();
        var roles = await contexte.Utilisateurs.RolesAsync(resultat.Valeur!.Id);
        roles.ShouldBe([Roles.Membre]);
    }

    private static TestContexte CreerContexte()
    {
        var maintenant = new DateTimeOffset(2026, 11, 25, 10, 0, 0, TimeSpan.Zero);
        var utilisateurs = new FakeUtilisateurRepository();
        var tokens = new FakeTokenService();
        var clock = new FakeClock(maintenant);
        var refreshTokens = new FakeRefreshTokenStore(clock);
        var compromis = new FakeVerificateurMotDePasseCompromis();
        var totp = new FakeTotpService();

        return new TestContexte(
            utilisateurs,
            refreshTokens,
            compromis,
            totp,
            maintenant,
            new AuthService(utilisateurs, tokens, refreshTokens, compromis, totp, clock));
    }

    private sealed record TestContexte(
        FakeUtilisateurRepository Utilisateurs,
        FakeRefreshTokenStore RefreshTokens,
        FakeVerificateurMotDePasseCompromis Compromis,
        FakeTotpService Totp,
        DateTimeOffset Maintenant,
        AuthService Service);
}
