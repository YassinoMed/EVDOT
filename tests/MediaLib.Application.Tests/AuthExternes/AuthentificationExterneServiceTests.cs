namespace MediaLib.Application.Tests.AuthExternes;

using MediaLib.Application.Ports;
using MediaLib.Application.Services.AuthExternes;
using MediaLib.Application.Tests.Fakes;
using MediaLib.Domain;
using MediaLib.Domain.Entities;
using Shouldly;
using Xunit;

/// <summary>Authentification sociale (ADR 0020) : inscription, connexion, liaison, garde-fous.</summary>
public sealed class AuthentificationExterneServiceTests
{
    private static readonly FakeClock Horloge = new(DateTimeOffset.UtcNow);

    [Fact]
    public async Task ConnexionExterneInscritNouveauMembreAvecJetons()
    {
        var (service, _) = CreerService(new IdentiteExterne("google", "sub-1", "nouveau@ext.test", true, "Nom", "Prenom"));

        var etat = (await service.DemarrerConnexionAsync("google", "/")).Valeur!.Etat;
        var resultat = await service.TerminerAsync("code-1", etat);

        resultat.EstSucces.ShouldBeTrue();
        resultat.Valeur!.Mode.ShouldBe("inscription");
        resultat.Valeur.Jetons.ShouldNotBeNull();
        resultat.Valeur.Jetons!.AccessToken.ShouldNotBeEmpty();
        resultat.Valeur.Jetons.RefreshToken.ShouldNotBeEmpty();
        resultat.Valeur.UrlRetour.ShouldBe("/");
    }

    [Fact]
    public async Task ConnexionExterneReutiliseLeCompteLieSansDupliquer()
    {
        var (service, utilisateurs) = CreerService(new IdentiteExterne("google", "sub-1", "membre@ext.test", true, "Nom", null));

        var etat1 = (await service.DemarrerConnexionAsync("google", "/")).Valeur!.Etat;
        var premier = await service.TerminerAsync("code-1", etat1);
        premier.EstSucces.ShouldBeTrue();
        premier.Valeur!.Mode.ShouldBe("inscription");

        var etat2 = (await service.DemarrerConnexionAsync("google", "/")).Valeur!.Etat;
        var deuxieme = await service.TerminerAsync("code-2", etat2);
        deuxieme.EstSucces.ShouldBeTrue();
        deuxieme.Valeur!.Mode.ShouldBe("connexion");

        var comptes = await service.ComptesAsync(await IdDeAsync(utilisateurs, "membre@ext.test"));
        comptes.Valeur!.Comptes.Count(c => c.Fournisseur == "google").ShouldBe(1);
    }

    [Fact]
    public async Task EgaliteEmailNeFusionnePasAutomatiquement()
    {
        var compteLocal = new Utilisateur(Guid.NewGuid().ToString("N"), "existant@local.test", "Local", "Compte", DateTimeOffset.UtcNow);
        var (service, utilisateurs) = CreerService(new IdentiteExterne("github", "gh-1", "existant@local.test", true, "Nom", null));
        utilisateurs.Ajouter(compteLocal, "MotDePasse1A");

        var etat = (await service.DemarrerConnexionAsync("github", "/")).Valeur!.Etat;
        var resultat = await service.TerminerAsync("code-1", etat);

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("compte-existant-lier-requis");
        resultat.Erreur.StatutHttp.ShouldBe(409);
    }

    [Fact]
    public async Task EmailNonVerifieRefuseInscription()
    {
        var (service, _) = CreerService(new IdentiteExterne("google", "sub-9", "nonverifie@ext.test", false, null, null));

        var etat = (await service.DemarrerConnexionAsync("google", "/")).Valeur!.Etat;
        var resultat = await service.TerminerAsync("code-1", etat);

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("email-non-verifie");
    }

    [Fact]
    public async Task LiaisonRattacheLeCompteCourantEtRefuseIdentiteDejaPrise()
    {
        var (service, _) = CreerService(new IdentiteExterne("github", "gh-2", "lie@ext.test", true, "Nom", null));

        var etat1 = (await service.DemarrerLiaisonAsync("github", "membre-1", "/profil/securite")).Valeur!.Etat;
        var liaison = await service.TerminerAsync("code-1", etat1);
        liaison.EstSucces.ShouldBeTrue();
        liaison.Valeur!.Mode.ShouldBe("liaison");
        liaison.Valeur.Jetons.ShouldBeNull();

        var etat2 = (await service.DemarrerLiaisonAsync("github", "membre-2", "/profil/securite")).Valeur!.Etat;
        var doublon = await service.TerminerAsync("code-2", etat2);
        doublon.EstSucces.ShouldBeFalse();
        doublon.Erreur!.Code.ShouldBe("identite-externe-dupliquee");
        doublon.Erreur.StatutHttp.ShouldBe(409);
    }

    [Fact]
    public async Task DeliaisonRefuseeSansMotDePasseNiAutreMethode()
    {
        var (service, utilisateurs) = CreerService(new IdentiteExterne("google", "sub-last", "seul@ext.test", true, "Nom", null));

        var etat = (await service.DemarrerConnexionAsync("google", "/")).Valeur!.Etat;
        var connexion = await service.TerminerAsync("code-1", etat);
        connexion.EstSucces.ShouldBeTrue();
        var utilisateurId = await IdDeAsync(utilisateurs, "seul@ext.test");

        var refus = await service.DeLierAsync(utilisateurId, "google");

        refus.EstSucces.ShouldBeFalse();
        refus.Erreur!.Code.ShouldBe("derniere-authentification");
        refus.Erreur.StatutHttp.ShouldBe(409);
    }

    [Fact]
    public async Task DeliaisonAutoriseeAvecMotDePasseLocal()
    {
        var (service, utilisateurs) = CreerService(new IdentiteExterne("google", "sub-pwd", "avecpwd@ext.test", true, "Nom", null));

        var etat = (await service.DemarrerConnexionAsync("google", "/")).Valeur!.Etat;
        await service.TerminerAsync("code-1", etat);
        var utilisateurId = await IdDeAsync(utilisateurs, "avecpwd@ext.test");
        utilisateurs.Ajouter(new Utilisateur(utilisateurId, "avecpwd@ext.test", "N", "P", DateTimeOffset.UtcNow), "MotDePasse1A");

        var retrait = await service.DeLierAsync(utilisateurId, "google");

        retrait.EstSucces.ShouldBeTrue();
        var comptes = await service.ComptesAsync(utilisateurId);
        comptes.Valeur!.Comptes.ShouldBeEmpty();
        comptes.Valeur.MotDePasseActif.ShouldBeTrue();
    }

    [Fact]
    public async Task CompteDesactiveRefuseConnexionExterneAvecErreurGenerique()
    {
        var (service, utilisateurs) = CreerService(new IdentiteExterne("google", "sub-off", "desactive@ext.test", true, "Nom", null));

        var etat1 = (await service.DemarrerConnexionAsync("google", "/")).Valeur!.Etat;
        var premiere = await service.TerminerAsync("code-1", etat1);
        premiere.EstSucces.ShouldBeTrue();
        var utilisateurId = await IdDeAsync(utilisateurs, "desactive@ext.test");
        await utilisateurs.DefinirActivationAsync(utilisateurId, false);

        var etat2 = (await service.DemarrerConnexionAsync("google", "/")).Valeur!.Etat;
        var reconnexion = await service.TerminerAsync("code-2", etat2);

        reconnexion.EstSucces.ShouldBeFalse();
        reconnexion.Erreur!.Code.ShouldBe("identifiants-invalides");
    }

    [Fact]
    public async Task UrlRetourNonLocaleRefusee()
    {
        var (service, _) = CreerService(new IdentiteExterne("google", "sub-x", "x@ext.test", true, null, null));

        var resultat = await service.DemarrerConnexionAsync("google", "https://site-malveillant.test/steal");

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("parametre-invalide");
    }

    [Fact]
    public async Task FournisseurInconnuRefuse()
    {
        var (service, _) = CreerService(new IdentiteExterne("facebook", "fb-1", "f@ext.test", true, null, null));

        var resultat = await service.DemarrerConnexionAsync("facebook", "/");

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("fournisseur-inconnu");
    }

    [Fact]
    public async Task LiaisonSansUtilisateurRefusee()
    {
        var (service, _) = CreerService(new IdentiteExterne("google", "sub-y", "y@ext.test", true, null, null));

        var resultat = await service.DemarrerLiaisonAsync("", "google", "/");

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("utilisateur-requis");
    }

    private static (AuthentificationExterneService Service, FakeUtilisateurRepository Utilisateurs) CreerService(
        IdentiteExterne identite)
    {
        var utilisateurs = new FakeUtilisateurRepository();
        var service = new AuthentificationExterneService(
            new FournisseurExterneDeterministe(identite),
            utilisateurs,
            new FakeTokenService(),
            new FakeRefreshTokenStore(Horloge),
            new FakeUnitOfWork(),
            Horloge);
        return (service, utilisateurs);
    }

    private static async Task<string> IdDeAsync(FakeUtilisateurRepository utilisateurs, string email)
    {
        var utilisateur = await utilisateurs.TrouverParEmailAsync(email);
        utilisateur.ShouldNotBeNull();
        return utilisateur!.Id;
    }
}

/// <summary>Fournisseur déterministe : renvoie toujours la même identité vérifiée (états usage unique).</summary>
internal sealed class FournisseurExterneDeterministe(IdentiteExterne identite) : IFournisseursExternes
{
    private readonly Dictionary<string, (string Mode, string? UtilisateurId, string UrlRetour)> _etats = [];

    public bool EstConfigure(string fournisseur) => true;

    public Task<Resultat<DemandeAutorisationExterne>> DemarrerAsync(
        string fournisseur,
        string urlRetour,
        CancellationToken ct = default)
        => DemarrerInterne(fournisseur, "connexion", null, urlRetour);

    public Task<Resultat<DemandeAutorisationExterne>> DemarrerLiaisonAsync(
        string fournisseur,
        string utilisateurId,
        string urlRetour,
        CancellationToken ct = default)
        => DemarrerInterne(fournisseur, "liaison", utilisateurId, urlRetour);

    public Task<Resultat<RappelExterne>> TerminerAsync(
        string code,
        string etat,
        CancellationToken ct = default)
    {
        if (!_etats.TryGetValue(etat, out var etatOauth))
        {
            return Task.FromResult(Resultat<RappelExterne>.Echec(
                new ErreurMetier("etat-oauth-invalide", "État invalide", "État consommé ou expiré.", 400)));
        }

        _etats.Remove(etat);
        return Task.FromResult(Resultat<RappelExterne>.Succes(
            new RappelExterne(identite, etatOauth.Mode, etatOauth.UtilisateurId, etatOauth.UrlRetour)));
    }

    private Task<Resultat<DemandeAutorisationExterne>> DemarrerInterne(
        string fournisseur,
        string mode,
        string? utilisateurId,
        string urlRetour)
    {
        var etat = Guid.NewGuid().ToString("N");
        _etats[etat] = (mode, utilisateurId, urlRetour);
        return Task.FromResult(Resultat<DemandeAutorisationExterne>.Succes(
            new DemandeAutorisationExterne($"https://fournisseur.test/authorize?state={etat}", etat)));
    }
}
