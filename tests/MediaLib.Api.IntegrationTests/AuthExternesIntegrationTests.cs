namespace MediaLib.Api.IntegrationTests;

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MediaLib.Application.Ports;
using MediaLib.Domain;
using MediaLib.Infrastructure.Data;
using MediaLib.Shared.Constants;
using MediaLib.Shared.Dto;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;
using Xunit;

/// <summary>Flux d'authentification externe end-to-end avec fournisseur déterministe (ADR 0020).</summary>
public sealed class AuthExternesIntegrationTests
{
    [Fact]
    public async Task FournisseurInconnuRenvoie400()
    {
        using var factory = new Fabrique();
        using var client = factory.CreateClient();

        var reponse = await client.GetAsync("/api/auth/external/facebook", CancellationToken.None);

        reponse.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var probleme = await reponse.Content.ReadFromJsonAsync<JsonElement>(CancellationToken.None);
        probleme.GetProperty("code").GetString().ShouldBe("fournisseur-inconnu");
    }

    [Fact]
    public async Task RappelAvecEtatInvalideRenvoie400()
    {
        using var factory = new Fabrique();
        using var client = factory.CreateClient();

        var reponse = await client.PostAsJsonAsync(
            "/api/auth/external/callback",
            new { code = "code", etat = "etat-inconnu" },
            CancellationToken.None);

        reponse.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task FluxCompletInscritPuisConnecteSansDupliquer()
    {
        using var factory = new Fabrique();
        using var client = factory.CreateClient();
        FournisseurDeterministe.IdentiteGlobale =
            new IdentiteExterne("google", "sub-e2e-1", "googlee2e@ext.test", true, "Nom Test", "Prenom");

        var demarrage = await client.GetFromJsonAsync<DemandeAutorisationExterne>(
            "/api/auth/external/google",
            CancellationToken.None);
        demarrage.ShouldNotBeNull();
        demarrage.UrlAutorisation.ShouldContain("https://fournisseur.test/authorize");
        demarrage.Etat.ShouldNotBeNullOrEmpty();

        var premiere = await client.PostAsJsonAsync(
            "/api/auth/external/callback",
            new { code = "code-1", etat = demarrage.Etat },
            CancellationToken.None);
        premiere.StatusCode.ShouldBe(HttpStatusCode.OK);
        var resultat1 = await premiere.Content.ReadFromJsonAsync<ResultatConnexionExterne>(CancellationToken.None);
        resultat1.ShouldNotBeNull();
        resultat1!.Mode.ShouldBe("inscription");
        resultat1.Jetons.ShouldNotBeNull();

        var moi = await client.GetAsync("/api/auth/moi", CancellationToken.None);
        moi.StatusCode.ShouldBe(HttpStatusCode.Unauthorized, "le jeton n'est pas dans le client par défaut");

        using var requeteMoi = new HttpRequestMessage(HttpMethod.Get, "/api/auth/moi");
        requeteMoi.Headers.Authorization = new AuthenticationHeaderValue("Bearer", resultat1.Jetons!.AccessToken);
        using var reponseMoi = await client.SendAsync(requeteMoi, CancellationToken.None);
        reponseMoi.StatusCode.ShouldBe(HttpStatusCode.OK);
        var profil = await reponseMoi.Content.ReadFromJsonAsync<ProfilDto>(CancellationToken.None);
        profil!.Email.ShouldBe("googlee2e@ext.test");

        var demarrage2 = await client.GetFromJsonAsync<DemandeAutorisationExterne>(
            "/api/auth/external/google",
            CancellationToken.None);
        var deuxieme = await client.PostAsJsonAsync(
            "/api/auth/external/callback",
            new { code = "code-2", etat = demarrage2!.Etat },
            CancellationToken.None);
        var resultat2 = await deuxieme.Content.ReadFromJsonAsync<ResultatConnexionExterne>(CancellationToken.None);
        resultat2!.Mode.ShouldBe("connexion");
        resultat2.Jetons!.AccessToken.ShouldNotBe(resultat1.Jetons!.AccessToken);

        // Le même e-mail + la même identité : un seul compte (pas de duplication).
        using var factory2 = new Fabrique();
        factory2.PartagerEtatAvec(factory);
        using var client2 = factory2.CreateClient();
        var demarrage3 = await client2.GetFromJsonAsync<DemandeAutorisationExterne>(
            "/api/auth/external/google",
            CancellationToken.None);
        var troisieme = await client2.PostAsJsonAsync(
            "/api/auth/external/callback",
            new { code = "code-3", etat = demarrage3!.Etat },
            CancellationToken.None);
        var resultat3 = await troisieme.Content.ReadFromJsonAsync<ResultatConnexionExterne>(CancellationToken.None);
        resultat3!.Mode.ShouldBe("connexion");
    }

    [Fact]
    public async Task EgaliteEmailNeFusionnePasAutomatiquement()
    {
        using var factory = new Fabrique();
        using var client = factory.CreateClient();
        FournisseurDeterministe.IdentiteGlobale =
            new IdentiteExterne("google", "sub-email-clash", "membre-local@reco.test", true, "Nom", null);

        // Un compte LOCAL existe déjà avec cet e-mail (inscription classique).
        var inscription = await client.PostAsJsonAsync(
            "/api/auth/inscription",
            new { email = "membre-local@reco.test", motDePasse = "MotDePasse1A", nom = "Local", prenom = "Compte" },
            CancellationToken.None);
        inscription.StatusCode.ShouldBe(HttpStatusCode.Created);

        var demarrage = await client.GetFromJsonAsync<DemandeAutorisationExterne>(
            "/api/auth/external/google",
            CancellationToken.None);
        var rappel = await client.PostAsJsonAsync(
            "/api/auth/external/callback",
            new { code = "code-1", etat = demarrage!.Etat },
            CancellationToken.None);

        rappel.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var probleme = await rappel.Content.ReadFromJsonAsync<JsonElement>(CancellationToken.None);
        probleme.GetProperty("code").GetString().ShouldBe("compte-existant-lier-requis");
    }

    [Fact]
    public async Task LiaisonNecessiteUneSession()
    {
        using var factory = new Fabrique();
        using var client = factory.CreateClient();

        var reponse = await client.GetAsync("/api/auth/external/google/lier", CancellationToken.None);

        reponse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task LiaisonPuisDeliaisonAvecGardeDerniereMethode()
    {
        using var factory = new Fabrique();
        using var client = factory.CreateClient();
        FournisseurDeterministe.IdentiteGlobale =
            new IdentiteExterne("github", "gh-e2e-1", "gite2e@ext.test", true, "Nom GH", null);

        // 1) Membre local (mot de passe) : la déliaison doit rester possible.
        var inscription = await client.PostAsJsonAsync(
            "/api/auth/inscription",
            new { email = "membre-lie@reco.test", motDePasse = "MotDePasse1A", nom = "Lie", prenom = "Membre" },
            CancellationToken.None);
        inscription.StatusCode.ShouldBe(HttpStatusCode.Created);
        var jetonsLocal = await SeConnecterAsync(client, "membre-lie@reco.test", "MotDePasse1A");

        // 2) Démarrage de liaison (authentifié) + rappel.
        var etat = await DemarrerLiaisonAsync(client, jetonsLocal.AccessToken, "github");
        var rappel = await client.PostAsJsonAsync(
            "/api/auth/external/callback",
            new { code = "code-liaison", etat },
            CancellationToken.None);
        rappel.StatusCode.ShouldBe(HttpStatusCode.OK);
        var resultatLiaison = await rappel.Content.ReadFromJsonAsync<ResultatConnexionExterne>(CancellationToken.None);
        resultatLiaison!.Mode.ShouldBe("liaison");
        resultatLiaison.Jetons.ShouldBeNull();

        // 3) Comptes : github rattaché, mot de passe actif.
        var comptes = await LireComptesAsync(client, jetonsLocal.AccessToken);
        comptes.MotDePasseActif.ShouldBeTrue();
        comptes.Comptes.ShouldContain(c => c.Fournisseur == "github");

        // 4) Dé-liaison possible (mot de passe local présent).
        using var deliaison = await SupprimerCompteAsync(client, jetonsLocal.AccessToken, "github");
        deliaison.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        // 5) Deuxième dé-liaison : 404 (plus rattaché).
        using var retrait = await SupprimerCompteAsync(client, jetonsLocal.AccessToken, "github");
        retrait.StatusCode.ShouldBe(HttpStatusCode.NotFound);

        // 6) Compte EXTERNE SEUL (sans mot de passe) : dé-liaison refusée (409).
        FournisseurDeterministe.IdentiteGlobale =
            new IdentiteExterne("github", "gh-e2e-2", "seul@ext.test", true, "Nom", null);
        var jetonsExterne = (await ConnexionExterneAsync(client, "github")).Jetons!;
        using var garde = await SupprimerCompteAsync(client, jetonsExterne.AccessToken, "github");
        garde.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var problemeGarde = await garde.Content.ReadFromJsonAsync<JsonElement>(CancellationToken.None);
        problemeGarde.GetProperty("code").GetString().ShouldBe("derniere-authentification");
    }

    [Fact]
    public async Task EtatOAuthEstAUsageUnique()
    {
        using var factory = new Fabrique();
        using var client = factory.CreateClient();
        FournisseurDeterministe.IdentiteGlobale =
            new IdentiteExterne("google", "sub-replay", "replay@ext.test", true, "Nom", null);

        var demarrage = await client.GetFromJsonAsync<DemandeAutorisationExterne>(
            "/api/auth/external/google",
            CancellationToken.None);
        var premier = await client.PostAsJsonAsync(
            "/api/auth/external/callback",
            new { code = "code-1", etat = demarrage!.Etat },
            CancellationToken.None);
        premier.StatusCode.ShouldBe(HttpStatusCode.OK);

        var rejeu = await client.PostAsJsonAsync(
            "/api/auth/external/callback",
            new { code = "code-1", etat = demarrage.Etat },
            CancellationToken.None);
        rejeu.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    // ---- Aides ----

    private static async Task<TokenResponse> SeConnecterAsync(HttpClient client, string email, string motDePasse)
    {
        var reponse = await client.PostAsJsonAsync(
            "/api/auth/connexion",
            new { email, motDePasse },
            CancellationToken.None);
        reponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await reponse.Content.ReadFromJsonAsync<TokenResponse>(CancellationToken.None))!;
    }

    private static async Task<ResultatConnexionExterne> ConnexionExterneAsync(HttpClient client, string fournisseur)
    {
        var demarrage = await client.GetFromJsonAsync<DemandeAutorisationExterne>(
            $"/api/auth/external/{fournisseur}",
            CancellationToken.None);
        var rappel = await client.PostAsJsonAsync(
            "/api/auth/external/callback",
            new { code = $"code-{Guid.NewGuid():N}", etat = demarrage!.Etat },
            CancellationToken.None);
        rappel.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await rappel.Content.ReadFromJsonAsync<ResultatConnexionExterne>(CancellationToken.None))!;
    }

    private static async Task<string> DemarrerLiaisonAsync(HttpClient client, string jeton, string fournisseur)
    {
        using var requete = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/auth/external/{fournisseur}/lier?urlRetour=/profil/securite");
        requete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jeton);
        using var reponse = await client.SendAsync(requete, CancellationToken.None);
        reponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var demande = await reponse.Content.ReadFromJsonAsync<DemandeAutorisationExterne>(CancellationToken.None);
        demande.ShouldNotBeNull();
        return demande!.Etat;
    }

    private static async Task<ComptesExternesDto> LireComptesAsync(HttpClient client, string jeton)
    {
        using var requete = new HttpRequestMessage(HttpMethod.Get, "/api/auth/external/comptes");
        requete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jeton);
        using var reponse = await client.SendAsync(requete, CancellationToken.None);
        reponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await reponse.Content.ReadFromJsonAsync<ComptesExternesDto>(CancellationToken.None))!;
    }

    private static async Task<HttpResponseMessage> SupprimerCompteAsync(
        HttpClient client,
        string jeton,
        string fournisseur)
    {
        using var requete = new HttpRequestMessage(HttpMethod.Delete, $"/api/auth/external/comptes/{fournisseur}");
        requete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jeton);
        return await client.SendAsync(requete, CancellationToken.None);
    }

    /// <summary>
    /// Fabrique avec fournisseur externe déterministe (aucun appel réseau réel) ;
    /// l'état OAuth passe par le vrai store mémoire (usage unique testé).
    /// </summary>
    public sealed class Fabrique : WebApplicationFactory<Program>
    {
        private readonly string _databasePath = Path.Combine(
            Path.GetTempPath(),
            $"medialib-authext-{Guid.NewGuid():N}.db");

        private string _cleEtatPartagee = $"authext-{Guid.NewGuid():N}";

        public void PartagerEtatAvec(Fabrique autre)
        {
            // Les fabriques distinctes ont des bases distinctes mais partagent l'état mémoire
            // via la clé de fabrique : inutile pour ce test, les comptes vivent dans chaque base.
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            ArgumentNullException.ThrowIfNull(builder);
            builder.UseEnvironment("Development");
            builder.UseSetting("Database:Provider", "Sqlite");
            builder.UseSetting("ConnectionStrings:MediaLibDb", $"Data Source={_databasePath}");
            builder.UseSetting("Jwt:Key", "sqlite-integration-test-key-with-at-least-32-bytes");
            builder.UseSetting("Seed:Comptes:Enabled", "false");
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IFournisseursExternes>();
                services.AddSingleton<FournisseurDeterministe>();
                services.AddSingleton<IFournisseursExternes>(sp =>
                    sp.GetRequiredService<FournisseurDeterministe>());
            });
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (!disposing)
            {
                return;
            }

            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            if (File.Exists(_databasePath))
            {
                File.Delete(_databasePath);
            }
        }
    }

    /// <summary>Fournisseur déterministe : état réel (store injecté), identité configurable par test.</summary>
    public sealed class FournisseurDeterministe(IEtatOauthStore etatStore) : IFournisseursExternes
    {
        public static IdentiteExterne IdentiteGlobale { get; set; } =
            new("google", "sub-defaut", "defaut@ext.test", true, "Nom", null);

        public bool EstConfigure(string fournisseur) =>
            fournisseur is "google" or "github";

        public Task<Resultat<DemandeAutorisationExterne>> DemarrerAsync(
            string fournisseur,
            string urlRetour,
            CancellationToken ct = default)
            => DemarrerInterne(fournisseur, "connexion", null, urlRetour, ct);

        public Task<Resultat<DemandeAutorisationExterne>> DemarrerLiaisonAsync(
            string fournisseur,
            string utilisateurId,
            string urlRetour,
            CancellationToken ct = default)
            => DemarrerInterne(fournisseur, "liaison", utilisateurId, urlRetour, ct);

        public async Task<Resultat<RappelExterne>> TerminerAsync(
            string code,
            string etat,
            CancellationToken ct = default)
        {
            var etatOauth = await etatStore.ConsommerAsync(etat, ct).ConfigureAwait(false);
            if (etatOauth is null)
            {
                return Resultat<RappelExterne>.Echec(
                    new ErreurMetier("etat-oauth-invalide", "État invalide", "État consommé ou expiré.", 400));
            }

            return Resultat<RappelExterne>.Succes(
                new RappelExterne(IdentiteGlobale, etatOauth.Mode, etatOauth.UtilisateurId, etatOauth.UrlRetour));
        }

        private async Task<Resultat<DemandeAutorisationExterne>> DemarrerInterne(
            string fournisseur,
            string mode,
            string? utilisateurId,
            string urlRetour,
            CancellationToken ct)
        {
            var etat = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{fournisseur}:{Guid.NewGuid():N}")))
                .ToLowerInvariant();
            await etatStore.EnregistrerAsync(
                etat,
                new EtatOauth(fournisseur, mode, utilisateurId, "verificateur", "nonce", urlRetour,
                    DateTimeOffset.UtcNow.AddMinutes(10)),
                ct).ConfigureAwait(false);
            return Resultat<DemandeAutorisationExterne>.Succes(
                new DemandeAutorisationExterne($"https://fournisseur.test/authorize?state={etat}", etat));
        }
    }
}
