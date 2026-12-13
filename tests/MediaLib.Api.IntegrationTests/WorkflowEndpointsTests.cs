namespace MediaLib.Api.IntegrationTests;

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MediaLib.Infrastructure.Data;
using MediaLib.Shared.Constants;
using MediaLib.Shared.Dto;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

public sealed class WorkflowEndpointsTests
{
    private const string GrapheValide =
        """{"noeuds":[{"id":"start","type":"start"},{"id":"fin","type":"end"}],"liens":[{"de":"start","vers":"fin"}]}""";

    private const string GrapheInvalide =
        """{"noeuds":[{"id":"fin","type":"end"}],"liens":[]}""";

    /// <summary>Factory SQLite dédiée : HIBP désactivé pour des tests déterministes (hors réseau).</summary>
    private sealed class WorkflowApiFactory : WebApplicationFactory<Program>
    {
        private readonly string _databasePath = Path.Combine(
            Path.GetTempPath(),
            $"medialib-workflow-tests-{Guid.NewGuid():N}.db");

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            ArgumentNullException.ThrowIfNull(builder);

            builder.UseEnvironment("Development");
            builder.UseSetting("Database:Provider", "Sqlite");
            builder.UseSetting("ConnectionStrings:MediaLibDb", $"Data Source={_databasePath}");
            builder.UseSetting(
                "Jwt:Key",
                "sqlite-integration-test-key-with-at-least-32-bytes");
            builder.UseSetting("Seed:Comptes:Enabled", "false");
            builder.UseSetting("Securite:Hibp:Enabled", "false");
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

    [Fact]
    public async Task GetWorkflowsSansJetonRetourne401()
    {
        using var factory = new WorkflowApiFactory();
        using var client = factory.CreateClient();

        using var reponse = await client.GetAsync("/api/admin/workflows", CancellationToken.None);

        reponse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetWorkflowsEnMembreRetourne403()
    {
        using var factory = new WorkflowApiFactory();
        using var client = factory.CreateClient();
        var jeton = await CompteAsync(client, "membre-workflow@example.test");

        using var requete = new HttpRequestMessage(HttpMethod.Get, "/api/admin/workflows");
        requete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jeton);
        using var reponse = await client.SendAsync(requete, CancellationToken.None);

        reponse.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task CycleDeVieCompletCreerActiverExecuterDesactiver()
    {
        using var factory = new WorkflowApiFactory();
        using var client = factory.CreateClient();
        var admin = await AdminAsync(factory, client, "admin-workflow@example.test");

        // Liste vide au départ.
        using (var requeteListe = new HttpRequestMessage(HttpMethod.Get, "/api/admin/workflows"))
        {
            requeteListe.Headers.Authorization = new AuthenticationHeaderValue("Bearer", admin);
            using var reponseListe = await client.SendAsync(requeteListe, CancellationToken.None);
            reponseListe.StatusCode.ShouldBe(HttpStatusCode.OK);
            var liste = await reponseListe.Content
                .ReadFromJsonAsync<List<WorkflowDefinitionDto>>(CancellationToken.None);
            liste.ShouldBeEmpty();
        }

        // Création : 201 + Location + brouillon.
        Guid id;
        using (var requeteCreation = new HttpRequestMessage(HttpMethod.Post, "/api/admin/workflows"))
        {
            requeteCreation.Headers.Authorization = new AuthenticationHeaderValue("Bearer", admin);
            requeteCreation.Content = JsonContent.Create(new WorkflowCreationRequest
            {
                Cle = "validation-avis",
                Nom = "Validation des avis",
                Description = "Avis en attente de modération",
                Declencheur = "avis.cree",
                GrapheJson = GrapheValide,
            });
            using var reponseCreation = await client.SendAsync(requeteCreation, CancellationToken.None);
            reponseCreation.StatusCode.ShouldBe(HttpStatusCode.Created);
            reponseCreation.Headers.Location.ShouldNotBeNull();
            var cree = await reponseCreation.Content
                .ReadFromJsonAsync<WorkflowDefinitionDto>(CancellationToken.None);
            cree.ShouldNotBeNull();
            cree.Cle.ShouldBe("validation-avis");
            cree.Statut.ShouldBe("Brouillon");
            id = cree.Id;
        }

        // Exécution d'un brouillon : 409 workflow-non-actif.
        using (var requeteExecBrouillon = new HttpRequestMessage(
            HttpMethod.Post, $"/api/admin/workflows/{id}/executer"))
        {
            requeteExecBrouillon.Headers.Authorization = new AuthenticationHeaderValue("Bearer", admin);
            requeteExecBrouillon.Content = JsonContent.Create(new WorkflowExecutionRequest { PayloadJson = "{}" });
            using var reponse = await client.SendAsync(requeteExecBrouillon, CancellationToken.None);
            reponse.StatusCode.ShouldBe(HttpStatusCode.Conflict);
            var problem = await reponse.Content.ReadFromJsonAsync<JsonElement>(CancellationToken.None);
            problem.GetProperty("code").GetString().ShouldBe("workflow-non-actif");
        }

        // Activation : 200 + statut Active.
        using (var requeteActivation = new HttpRequestMessage(
            HttpMethod.Post, $"/api/admin/workflows/{id}/activer"))
        {
            requeteActivation.Headers.Authorization = new AuthenticationHeaderValue("Bearer", admin);
            using var reponse = await client.SendAsync(requeteActivation, CancellationToken.None);
            reponse.StatusCode.ShouldBe(HttpStatusCode.OK);
            var actif = await reponse.Content
                .ReadFromJsonAsync<WorkflowDefinitionDto>(CancellationToken.None);
            actif.ShouldNotBeNull();
            actif.Statut.ShouldBe("Active");
        }

        // Exécution d'un workflow actif : 204.
        using (var requeteExec = new HttpRequestMessage(
            HttpMethod.Post, $"/api/admin/workflows/{id}/executer"))
        {
            requeteExec.Headers.Authorization = new AuthenticationHeaderValue("Bearer", admin);
            requeteExec.Content = JsonContent.Create(new WorkflowExecutionRequest
            {
                PayloadJson = """{"avisId": 42}""",
            });
            using var reponse = await client.SendAsync(requeteExec, CancellationToken.None);
            reponse.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        // Désactivation : 200 + statut Desactivee.
        using (var requeteDesactivation = new HttpRequestMessage(
            HttpMethod.Post, $"/api/admin/workflows/{id}/desactiver"))
        {
            requeteDesactivation.Headers.Authorization = new AuthenticationHeaderValue("Bearer", admin);
            using var reponse = await client.SendAsync(requeteDesactivation, CancellationToken.None);
            reponse.StatusCode.ShouldBe(HttpStatusCode.OK);
            var desactive = await reponse.Content
                .ReadFromJsonAsync<WorkflowDefinitionDto>(CancellationToken.None);
            desactive.ShouldNotBeNull();
            desactive.Statut.ShouldBe("Desactivee");
        }
    }

    [Fact]
    public async Task CreerWorkflowCleDejaUtiliseeRetourne409()
    {
        using var factory = new WorkflowApiFactory();
        using var client = factory.CreateClient();
        var admin = await AdminAsync(factory, client, "admin-doublon@example.test");

        for (var i = 0; i < 2; i++)
        {
            using var requete = new HttpRequestMessage(HttpMethod.Post, "/api/admin/workflows");
            requete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", admin);
            requete.Content = JsonContent.Create(new WorkflowCreationRequest
            {
                Cle = "doublon",
                Nom = "Workflow doublon",
                Declencheur = "test",
                GrapheJson = GrapheValide,
            });
            using var reponse = await client.SendAsync(requete, CancellationToken.None);
            if (i == 0)
            {
                reponse.StatusCode.ShouldBe(HttpStatusCode.Created);
            }
            else
            {
                reponse.StatusCode.ShouldBe(HttpStatusCode.Conflict);
                var problem = await reponse.Content.ReadFromJsonAsync<JsonElement>(CancellationToken.None);
                problem.GetProperty("code").GetString().ShouldBe("workflow-cle-deja-utilisee");
            }
        }
    }

    [Fact]
    public async Task CreerWorkflowGrapheInvalideRetourne400()
    {
        using var factory = new WorkflowApiFactory();
        using var client = factory.CreateClient();
        var admin = await AdminAsync(factory, client, "admin-invalide@example.test");

        using var requete = new HttpRequestMessage(HttpMethod.Post, "/api/admin/workflows");
        requete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", admin);
        requete.Content = JsonContent.Create(new WorkflowCreationRequest
        {
            Cle = "graphe-casse",
            Nom = "Graphe cassé",
            Declencheur = "test",
            GrapheJson = GrapheInvalide,
        });
        using var reponse = await client.SendAsync(requete, CancellationToken.None);

        reponse.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await reponse.Content.ReadFromJsonAsync<JsonElement>(CancellationToken.None);
        problem.GetProperty("code").GetString().ShouldBe("workflow-graphe-invalide");
    }

    private static async Task<string> CompteAsync(HttpClient client, string email)
    {
        using var inscription = await client.PostAsJsonAsync(
            "/api/auth/inscription",
            new { email, motDePasse = "Workflow1A", nom = "Test", prenom = "Workflow" },
            CancellationToken.None);
        inscription.StatusCode.ShouldBe(HttpStatusCode.Created);

        using var connexion = await client.PostAsJsonAsync(
            "/api/auth/connexion",
            new { email, motDePasse = "Workflow1A" },
            CancellationToken.None);
        connexion.StatusCode.ShouldBe(HttpStatusCode.OK);
        var jetons = await connexion.Content.ReadFromJsonAsync<TokenResponse>(CancellationToken.None);
        return jetons!.AccessToken;
    }

    private static async Task<string> AdminAsync(
        WebApplicationFactory<Program> factory,
        HttpClient client,
        string email)
    {
        await CompteAsync(client, email);
        using var scope = factory.Services.CreateScope();
        var utilisateurs = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var utilisateur = await utilisateurs.FindByEmailAsync(email);
        utilisateur.ShouldNotBeNull();
        (await utilisateurs.AddToRoleAsync(utilisateur, Roles.Admin)).Succeeded.ShouldBeTrue();

        // Nouvelle connexion : le JWT doit contenir le rôle Admin fraîchement ajouté.
        using var connexion = await client.PostAsJsonAsync(
            "/api/auth/connexion",
            new { email, motDePasse = "Workflow1A" },
            CancellationToken.None);
        connexion.StatusCode.ShouldBe(HttpStatusCode.OK);
        var jetons = await connexion.Content
            .ReadFromJsonAsync<TokenResponse>(CancellationToken.None);
        return jetons!.AccessToken;
    }
}
