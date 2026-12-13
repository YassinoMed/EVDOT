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

    [Fact]
    public async Task ModifierProfilAsyncNormaliseEtMetAJourEmailNomPrenom()
    {
        var contexte = CreerContexte();
        var utilisateur = new Utilisateur(
            "membre-1",
            "membre@example.test",
            "Ancien",
            "Nom",
            contexte.Maintenant);
        contexte.Utilisateurs.Ajouter(utilisateur, "MotDePasse1");
        contexte.Utilisateurs.DefinirRoles(utilisateur.Id, Roles.Membre);

        var resultat = await contexte.Service.ModifierProfilAsync(utilisateur.Id, new ProfilMajRequest
        {
            Email = "  Nouveau@Example.TEST ",
            Nom = "  Dupont  ",
            Prenom = " Camille ",
        });

        resultat.EstSucces.ShouldBeTrue();
        resultat.Valeur!.Email.ShouldBe("nouveau@example.test");
        resultat.Valeur.Nom.ShouldBe("Dupont");
        resultat.Valeur.Prenom.ShouldBe("Camille");
        resultat.Valeur.Role.ShouldBe(Roles.Membre);

        var relu = await contexte.Utilisateurs.TrouverParIdAsync(utilisateur.Id);
        relu.ShouldNotBeNull();
        relu.Email.ShouldBe("nouveau@example.test");
        relu.Nom.ShouldBe("Dupont");
    }

    [Fact]
    public async Task ModifierProfilAsyncEmailDejaUtiliseParUnAutreCompteRetourne409()
    {
        var contexte = CreerContexte();
        var utilisateur = new Utilisateur(
            "membre-1",
            "membre@example.test",
            "Membre",
            "Test",
            contexte.Maintenant);
        var autre = new Utilisateur(
            "membre-2",
            "autre@example.test",
            "Autre",
            "Compte",
            contexte.Maintenant);
        contexte.Utilisateurs.Ajouter(utilisateur, "MotDePasse1");
        contexte.Utilisateurs.Ajouter(autre, "MotDePasse1");

        var resultat = await contexte.Service.ModifierProfilAsync(utilisateur.Id, new ProfilMajRequest
        {
            Email = "AUTRE@example.test",
            Nom = "Membre",
            Prenom = "Test",
        });

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur.ShouldBe(ErreurMetier.EmailDejaUtilise);
        var relu = await contexte.Utilisateurs.TrouverParIdAsync(utilisateur.Id);
        relu.ShouldNotBeNull();
        relu.Email.ShouldBe("membre@example.test");
    }

    [Fact]
    public async Task ModifierProfilAsyncMemeEmailAvecCasseDifferenteEstAccepte()
    {
        var contexte = CreerContexte();
        var utilisateur = new Utilisateur(
            "membre-1",
            "membre@example.test",
            "Membre",
            "Test",
            contexte.Maintenant);
        contexte.Utilisateurs.Ajouter(utilisateur, "MotDePasse1");

        var resultat = await contexte.Service.ModifierProfilAsync(utilisateur.Id, new ProfilMajRequest
        {
            Email = "MEMBRE@example.test",
            Nom = "NouveauNom",
            Prenom = "Test",
        });

        resultat.EstSucces.ShouldBeTrue();
        resultat.Valeur!.Email.ShouldBe("membre@example.test");
        resultat.Valeur.Nom.ShouldBe("NouveauNom");
    }

    [Fact]
    public async Task ModifierProfilAsyncUtilisateurIntrouvableRetourne404()
    {
        var contexte = CreerContexte();

        var resultat = await contexte.Service.ModifierProfilAsync("inconnu", new ProfilMajRequest
        {
            Email = "membre@example.test",
        });

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur.ShouldBe(ErreurMetier.UtilisateurIntrouvable);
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
