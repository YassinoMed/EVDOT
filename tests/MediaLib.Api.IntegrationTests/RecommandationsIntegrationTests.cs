namespace MediaLib.Api.IntegrationTests;

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MediaLib.Infrastructure.Data;
using MediaLib.Shared.Constants;
using MediaLib.Shared.Dto;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

/// <summary>API du moteur de recommandation hybride (ADR 0018) sur base SQLite réelle.</summary>
public sealed class RecommandationsIntegrationTests
{
    [Fact]
    public async Task MesRecommandationsSansAuthentificationSontRefusees()
    {
        using var factory = new SqliteApiFactory();
        using var client = factory.CreateClient();

        var reponse = await client.GetAsync("/api/recommandations/moi", CancellationToken.None);

        reponse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ColdStartProposeLaTendanceAvecDemarrageAFroid()
    {
        using var factory = new SqliteApiFactory();
        using var client = factory.CreateClient();
        var admin = await AdminAsync(factory, client, "admin-reco@reco.test");
        var livre1 = await CreerLivreAsync(client, admin.Jeton, "reco-populaire");
        await EmprunterParMembreAsync(factory, client, "membre-x@reco.test", livre1);

        var membre = await MembreAsync(factory, client, "membre-cold@reco.test");
        var resultat = await LireRecommandationsAsync(client, membre.Jeton, "/api/recommandations/moi");

        resultat.DemarrageAFroid.ShouldBeTrue();
        resultat.VersionModele.ShouldNotBeNullOrEmpty();
        resultat.Items.ShouldNotBeNull();
        resultat.Items.ShouldContain(item => item.LivreId == livre1);
        resultat.Items.All(item => item.Explications.Count > 0).ShouldBeTrue();
    }

    [Fact]
    public async Task RecommandationsPersonnaliseesExcluentDejaEmpruntesEtIndisponibles()
    {
        using var factory = new SqliteApiFactory();
        using var client = factory.CreateClient();
        var admin = await AdminAsync(factory, client, "admin-reco2@reco.test");
        var livreA = await CreerLivreAsync(client, admin.Jeton, "reco-a");
        var livreB = await CreerLivreAsync(client, admin.Jeton, "reco-b");
        var livreC = await CreerLivreAsync(client, admin.Jeton, "reco-c");

        // Membre1 emprunte A ; un autre lecteur emprunte A puis C (signal collaboratif).
        var membreH1 = await MembreAsync(factory, client, "membre-h1@reco.test");
        await EmprunterCommeAsync(client, membreH1.Jeton, livreA);
        var membreH2 = await MembreAsync(factory, client, "membre-h2@reco.test");
        await EmprunterCommeAsync(client, membreH2.Jeton, livreA);
        await EmprunterCommeAsync(client, membreH2.Jeton, livreC);

        var resultat = await LireRecommandationsAsync(client, membreH1.Jeton, "/api/recommandations/moi");

        resultat.DemarrageAFroid.ShouldBeFalse();
        resultat.Items.ShouldNotContain(item => item.LivreId == livreA, "déjà emprunté : anti-répétition");
        var itemC = resultat.Items.FirstOrDefault(item => item.LivreId == livreC);
        itemC.ShouldNotBeNull("co-emprunt : le lecteur similaire a emprunté C");
        itemC.ScoresDetailles.ShouldContainKey("collaboratif");
    }

    [Fact]
    public async Task TendanceClasseParPopulariteDecroissanteEtEstPublique()
    {
        using var factory = new SqliteApiFactory();
        using var client = factory.CreateClient();
        var admin = await AdminAsync(factory, client, "admin-tendance@reco.test");
        var livrePopulaire = await CreerLivreAsync(client, admin.Jeton, "tendance-top");
        var livreMoinsPopulaire = await CreerLivreAsync(client, admin.Jeton, "tendance-bas");

        await EmprunterParMembreAsync(factory, client, "lecteur-1@reco.test", livrePopulaire);
        await EmprunterParMembreAsync(factory, client, "lecteur-2@reco.test", livrePopulaire);
        await EmprunterParMembreAsync(factory, client, "lecteur-3@reco.test", livreMoinsPopulaire);

        var resultat = await LireRecommandationsAsync(client, jeton: null, "/api/recommandations/tendance");

        resultat.Items.ShouldNotBeEmpty();
        resultat.Items[0].LivreId.ShouldBe(livrePopulaire);
        resultat.Items.ShouldContain(item => item.LivreId == livreMoinsPopulaire);
        var items = resultat.Items.ToList();
        var indexPopulaire = items.FindIndex(item => item.LivreId == livrePopulaire);
        var indexAutre = items.FindIndex(item => item.LivreId == livreMoinsPopulaire);
        indexPopulaire.ShouldBeLessThan(indexAutre);
    }

    [Fact]
    public async Task SimilairesExclutLeLivreReferenceEtEstPublic()
    {
        using var factory = new SqliteApiFactory();
        using var client = factory.CreateClient();
        var admin = await AdminAsync(factory, client, "admin-similaires@reco.test");
        var livre1 = await CreerLivreAsync(client, admin.Jeton, "similaires-ref");
        var livre2 = await CreerLivreAsync(client, admin.Jeton, "similaires-pair");

        var resultat = await LireRecommandationsAsync(client, jeton: null, $"/api/recommandations/similaires/{livre1}");

        resultat.Items.ShouldNotContain(item => item.LivreId == livre1);
        resultat.Items.ShouldNotBeNull();
    }

    [Fact]
    public async Task SimilairesLivreInconnuRetourne404()
    {
        using var factory = new SqliteApiFactory();
        using var client = factory.CreateClient();

        var reponse = await client.GetAsync("/api/recommandations/similaires/99999", CancellationToken.None);

        reponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task FeedbackTraceEtValide()
    {
        using var factory = new SqliteApiFactory();
        using var client = factory.CreateClient();
        var admin = await AdminAsync(factory, client, "admin-feedback@reco.test");
        var livre = await CreerLivreAsync(client, admin.Jeton, "feedback-livre");
        var membre = await MembreAsync(factory, client, "membre-feedback@reco.test");

        using var ok = await PostFeedbackAsync(client, membre.Jeton, livre, "interesse");
        ok.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        using var invalide = await PostFeedbackAsync(client, membre.Jeton, livre, "type-fantaisiste");
        invalide.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        using var inconnu = await PostFeedbackAsync(client, membre.Jeton, 99999, "interesse");
        inconnu.StatusCode.ShouldBe(HttpStatusCode.NotFound);

        using var sansJeton = await PostFeedbackAsync(client, jeton: null, livre, "interesse");
        sansJeton.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    private static async Task<HttpResponseMessage> PostFeedbackAsync(
        HttpClient client,
        string? jeton,
        int livreId,
        string type)
    {
        using var requete = new HttpRequestMessage(HttpMethod.Post, $"/api/recommandations/feedback/{livreId}")
        {
            Content = JsonContent.Create(new { type }),
        };
        if (!string.IsNullOrEmpty(jeton))
        {
            requete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jeton);
        }

        return await client.SendAsync(requete, CancellationToken.None);
    }

    private static async Task<RecommandationsResultat> LireRecommandationsAsync(
        HttpClient client,
        string? jeton,
        string chemin)
    {
        using var requete = new HttpRequestMessage(HttpMethod.Get, chemin);
        if (!string.IsNullOrEmpty(jeton))
        {
            requete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jeton);
        }

        using var reponse = await client.SendAsync(requete, CancellationToken.None);
        reponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var resultat = await reponse.Content
            .ReadFromJsonAsync<RecommandationsResultat>(CancellationToken.None);
        resultat.ShouldNotBeNull();
        return resultat!;
    }

    private static async Task<(string Jeton, string Email)> MembreAsync(
        WebApplicationFactory<Program> factory,
        HttpClient client,
        string email)
    {
        using var inscription = await client.PostAsJsonAsync(
            "/api/auth/inscription",
            new { email, motDePasse = "Recommand1A", nom = "Membre", prenom = "Test" },
            CancellationToken.None);
        inscription.StatusCode.ShouldBe(HttpStatusCode.Created);

        using var connexion = await client.PostAsJsonAsync(
            "/api/auth/connexion",
            new { email, motDePasse = "Recommand1A" },
            CancellationToken.None);
        connexion.StatusCode.ShouldBe(HttpStatusCode.OK);
        var jetons = await connexion.Content.ReadFromJsonAsync<TokenResponse>(CancellationToken.None);
        jetons.ShouldNotBeNull();
        return (jetons!.AccessToken, email);
    }

    private static async Task<(string Jeton, string Email)> AdminAsync(
        WebApplicationFactory<Program> factory,
        HttpClient client,
        string email)
    {
        await MembreAsync(factory, client, email);
        using var scope = factory.Services.CreateScope();
        var utilisateurs = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var utilisateur = await utilisateurs.FindByEmailAsync(email);
        utilisateur.ShouldNotBeNull();
        (await utilisateurs.AddToRoleAsync(utilisateur!, Roles.Admin)).Succeeded.ShouldBeTrue();

        using var connexion = await client.PostAsJsonAsync(
            "/api/auth/connexion",
            new { email, motDePasse = "Recommand1A" },
            CancellationToken.None);
        connexion.StatusCode.ShouldBe(HttpStatusCode.OK);
        var jetons = await connexion.Content.ReadFromJsonAsync<TokenResponse>(CancellationToken.None);
        jetons.ShouldNotBeNull();
        return (jetons!.AccessToken, email);
    }

    /// <summary>Crée un livre (exemplaire unique, même catégorie/auteur du seed) et retourne son id.</summary>
    private static async Task<int> CreerLivreAsync(HttpClient client, string jetonAdmin, string suffixe)
    {
        var auteurs = await client.GetFromJsonAsync<List<AuteurDto>>("/api/auteurs", CancellationToken.None);
        var categories = await client.GetFromJsonAsync<List<CategorieDto>>("/api/categories", CancellationToken.None);
        auteurs.ShouldNotBeNull();
        auteurs.ShouldNotBeEmpty();
        categories.ShouldNotBeNull();
        categories.ShouldNotBeEmpty();

        using var requete = new HttpRequestMessage(HttpMethod.Post, "/api/livres")
        {
            Content = JsonContent.Create(new LivreCreer
            {
                Titre = $"Livre recommandations {suffixe}",
                Isbn = IsbnTreizeValide(),
                NombreExemplaires = 3,
                AuteurId = auteurs[0].Id,
                CategorieId = categories[0].Id,
            }),
        };
        requete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jetonAdmin);
        using var reponse = await client.SendAsync(requete, CancellationToken.None);
        reponse.StatusCode.ShouldBe(HttpStatusCode.Created);
        var livre = await reponse.Content.ReadFromJsonAsync<LivreDetail>(CancellationToken.None);
        livre.ShouldNotBeNull();
        return livre!.Id;
    }

    /// <summary>Inscrit un membre puis emprunte le livre donné (retourne son jeton).</summary>
    private static async Task EmprunterParMembreAsync(
        WebApplicationFactory<Program> factory,
        HttpClient client,
        string email,
        int livreId)
    {
        var (jeton, _) = await MembreAsync(factory, client, email);
        await EmprunterCommeAsync(client, jeton, livreId);
    }

    private static async Task EmprunterCommeAsync(HttpClient client, string jeton, int livreId)
    {
        using var requete = new HttpRequestMessage(HttpMethod.Post, "/api/emprunts")
        {
            Content = JsonContent.Create(new EmpruntCreer { LivreId = livreId }),
        };
        requete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jeton);
        using var reponse = await client.SendAsync(requete, CancellationToken.None);
        reponse.StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    private static string IsbnTreizeValide()
    {
        var chiffres = new List<int> { 9, 7, 8 };
        for (var i = 0; i < 9; i++)
        {
            chiffres.Add(Random.Shared.Next(0, 10));
        }

        var somme = 0;
        for (var i = 0; i < 12; i++)
        {
            somme += chiffres[i] * (i % 2 == 0 ? 1 : 3);
        }

        chiffres.Add((10 - (somme % 10)) % 10);
        return string.Concat(chiffres);
    }
}
