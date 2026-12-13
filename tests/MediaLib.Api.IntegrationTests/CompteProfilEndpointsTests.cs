namespace MediaLib.Api.IntegrationTests;

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MediaLib.Shared.Dto;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Shouldly;
using Xunit;

public sealed class CompteProfilEndpointsTests
{
    /// <summary>Factory SQLite dédiée : HIBP désactivé pour des tests déterministes (hors réseau).</summary>
    private sealed class CompteProfilApiFactory : WebApplicationFactory<Program>
    {
        private readonly string _databasePath = Path.Combine(
            Path.GetTempPath(),
            $"medialib-compte-tests-{Guid.NewGuid():N}.db");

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
    public async Task PutProfilSansJetonRetourne401()
    {
        using var factory = new CompteProfilApiFactory();
        using var client = factory.CreateClient();

        using var reponse = await client.PutAsJsonAsync(
            "/api/compte/profil",
            new ProfilMajRequest { Email = "membre@example.test" },
            CancellationToken.None);

        reponse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task PutProfilMetAJourLesInfosEtMoiRefleteLeChangement()
    {
        using var factory = new CompteProfilApiFactory();
        using var client = factory.CreateClient();
        var jeton = await CompteAsync(client, "membre-profil@example.test");

        using var requete = new HttpRequestMessage(
            HttpMethod.Put,
            "/api/compte/profil")
        {
            Content = JsonContent.Create(new ProfilMajRequest
            {
                Email = "nouveau@example.test",
                Nom = "Dupont",
                Prenom = "Camille",
            }),
        };
        requete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jeton);
        using var reponse = await client.SendAsync(requete, CancellationToken.None);

        reponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var profil = await reponse.Content.ReadFromJsonAsync<ProfilDto>(CancellationToken.None);
        profil.ShouldNotBeNull();
        profil.Email.ShouldBe("nouveau@example.test");
        profil.Nom.ShouldBe("Dupont");
        profil.Prenom.ShouldBe("Camille");

        using var requeteMoi = new HttpRequestMessage(HttpMethod.Get, "/api/auth/moi");
        requeteMoi.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jeton);
        using var reponseMoi = await client.SendAsync(requeteMoi, CancellationToken.None);
        reponseMoi.StatusCode.ShouldBe(HttpStatusCode.OK);
        var moi = await reponseMoi.Content.ReadFromJsonAsync<ProfilDto>(CancellationToken.None);
        moi.ShouldNotBeNull();
        moi.Email.ShouldBe("nouveau@example.test");
        moi.Nom.ShouldBe("Dupont");
    }

    [Fact]
    public async Task PutProfilEmailDejaUtiliseParUnAutreCompteRetourne409()
    {
        using var factory = new CompteProfilApiFactory();
        using var client = factory.CreateClient();
        await CompteAsync(client, "deja-pris@example.test");
        var jeton = await CompteAsync(client, "membre-conflit@example.test");

        using var requete = new HttpRequestMessage(HttpMethod.Put, "/api/compte/profil")
        {
            Content = JsonContent.Create(new ProfilMajRequest { Email = "deja-pris@example.test" }),
        };
        requete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jeton);
        using var reponse = await client.SendAsync(requete, CancellationToken.None);

        reponse.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var problem = await reponse.Content.ReadFromJsonAsync<JsonElement>(CancellationToken.None);
        problem.GetProperty("status").GetInt32().ShouldBe(409);
        problem.TryGetProperty("code", out var code).ShouldBeTrue();
        code.GetString().ShouldBe("email-deja-utilise");
    }

    [Fact]
    public async Task PutProfilEmailInvalideRetourne400AvecErreursDeValidation()
    {
        using var factory = new CompteProfilApiFactory();
        using var client = factory.CreateClient();
        var jeton = await CompteAsync(client, "membre-invalide@example.test");

        using var requete = new HttpRequestMessage(HttpMethod.Put, "/api/compte/profil")
        {
            Content = JsonContent.Create(new ProfilMajRequest { Email = "pas-un-email" }),
        };
        requete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jeton);
        using var reponse = await client.SendAsync(requete, CancellationToken.None);

        reponse.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await reponse.Content.ReadFromJsonAsync<JsonElement>(CancellationToken.None);
        problem.GetProperty("status").GetInt32().ShouldBe(400);
        problem.TryGetProperty("errors", out var errors).ShouldBeTrue();
        errors.TryGetProperty("Email", out _).ShouldBeTrue();
    }

    private static async Task<string> CompteAsync(HttpClient client, string email)
    {
        using var inscription = await client.PostAsJsonAsync(
            "/api/auth/inscription",
            new { email, motDePasse = "ProfilTest1A", nom = "Membre", prenom = "Test" },
            CancellationToken.None);
        inscription.StatusCode.ShouldBe(HttpStatusCode.Created);

        using var connexion = await client.PostAsJsonAsync(
            "/api/auth/connexion",
            new { email, motDePasse = "ProfilTest1A" },
            CancellationToken.None);
        connexion.StatusCode.ShouldBe(HttpStatusCode.OK);
        var jetons = await connexion.Content.ReadFromJsonAsync<TokenResponse>(CancellationToken.None);
        return jetons!.AccessToken;
    }
}
