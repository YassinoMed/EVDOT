namespace MediaLib.Api.IntegrationTests;

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MediaLib.Application.Assistant;
using MediaLib.Application.Exceptions;
using MediaLib.Application.Ports;
using MediaLib.Infrastructure.Data;
using MediaLib.Shared.Constants;
using MediaLib.Shared.Dto;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Shouldly;
using Xunit;

public sealed class AssistantEndpointsTests
{
    [Fact]
    public async Task PoserQuestionSansJetonEstRefusee()
    {
        using var factory = new AssistantApiFactory();
        using var client = factory.CreateClient();

        var reponse = await client.PostAsJsonAsync(
            "/api/assistant/messages",
            new AssistantQuestion { Message = "Quels livres sont disponibles ?" },
            CancellationToken.None);

        reponse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task QuestionInvalideRenvoieProblemDetails400()
    {
        using var factory = new AssistantApiFactory();
        using var client = factory.CreateClient();
        var jeton = await CompteAsync(factory, client, "membre-invalide@assistant.test");

        using var requete = new HttpRequestMessage(HttpMethod.Post, "/api/assistant/messages")
        {
            Content = JsonContent.Create(new AssistantQuestion { Message = "a" }),
        };
        requete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jeton);
        using var reponse = await client.SendAsync(requete, CancellationToken.None);

        reponse.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await reponse.Content
            .ReadFromJsonAsync<Dictionary<string, System.Text.Json.JsonElement>>(CancellationToken.None)
            ;
        problem.ShouldNotBeNull();
        problem["status"].GetInt32().ShouldBe(400);
        problem.ShouldContainKey("errors");
    }

    [Fact]
    public async Task LimiteDeConversationsRenvoieProblemDetails409()
    {
        using var factory = new AssistantApiFactory(new Dictionary<string, string>
        {
            ["Assistant:MaxConversations"] = "1",
        });
        using var client = factory.CreateClient();
        var jeton = await CompteAsync(factory, client, "membre-limite@assistant.test");

        await PoserQuestionAsync(client, jeton, "Première conversation.");

        using var requete = new HttpRequestMessage(HttpMethod.Post, "/api/assistant/messages")
        {
            Content = JsonContent.Create(new AssistantQuestion { Message = "Deuxième conversation." }),
        };
        requete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jeton);
        using var reponse = await client.SendAsync(requete, CancellationToken.None);

        reponse.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var problem = await reponse.Content
            .ReadFromJsonAsync<Dictionary<string, System.Text.Json.JsonElement>>(CancellationToken.None)
            ;
        problem.ShouldNotBeNull();
        problem["status"].GetInt32().ShouldBe(409);
        problem["code"].GetString().ShouldBe("assistant-limite-conversations");
    }

    [Fact]
    public async Task QuotaJournalierRenvoieProblemDetails429()
    {
        using var factory = new AssistantApiFactory(new Dictionary<string, string>
        {
            ["Assistant:MaxMessagesParJour"] = "2",
        });
        using var client = factory.CreateClient();
        var jeton = await CompteAsync(factory, client, "membre-quota@assistant.test");

        await PoserQuestionAsync(client, jeton, "Première question.");
        await PoserQuestionAsync(client, jeton, "Deuxième question.");

        using var requete = new HttpRequestMessage(HttpMethod.Post, "/api/assistant/messages")
        {
            Content = JsonContent.Create(new AssistantQuestion { Message = "Troisième question." }),
        };
        requete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jeton);
        using var reponse = await client.SendAsync(requete, CancellationToken.None);

        reponse.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        var problem = await reponse.Content
            .ReadFromJsonAsync<Dictionary<string, System.Text.Json.JsonElement>>(CancellationToken.None)
            ;
        problem.ShouldNotBeNull();
        problem["status"].GetInt32().ShouldBe(429);
        problem["code"].GetString().ShouldBe("assistant-quota-journalier");
    }

    [Fact]
    public async Task PoserQuestionRenvoieUneReponseAvecSourcesEtCitationsValides()
    {
        using var factory = new AssistantApiFactory();
        using var client = factory.CreateClient();
        var jeton = await CompteAsync(factory, client, "membre-a@assistant.test");
        var admin = await AdminAsync(factory, client, "admin-index@assistant.test");
        await ReindexerAsync(factory, admin);

        using var requete = new HttpRequestMessage(HttpMethod.Post, "/api/assistant/messages")
        {
            Content = JsonContent.Create(new AssistantQuestion { Message = "Parle-moi de Dune." }),
        };
        requete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jeton);
        using var reponse = await client.SendAsync(requete, CancellationToken.None);

        reponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var resultat = await reponse.Content
            .ReadFromJsonAsync<AssistantReponse>(CancellationToken.None)
            ;
        resultat.ShouldNotBeNull();
        resultat.Sources.ShouldNotBeEmpty();
        resultat.Citations.ShouldNotBeEmpty();
        resultat.Citations[0].SourceId.ShouldBe(resultat.Sources[0].SourceId);
        resultat.Reponse.ShouldContain("[S1]");
        resultat.Modele.ShouldBe("fake-1");
        resultat.JetonsEntree.ShouldBe(10);
        resultat.JetonsSortie.ShouldBe(10);
        resultat.LatenceMs.ShouldNotBeNull();
        resultat.LatenceMs.Value.ShouldBeGreaterThanOrEqualTo(0);
    }

    [Fact]
    public async Task PoserQuestionSurUnLivreInclutUneSourceLiveLueEnBaseDeDonnees()
    {
        // Règle « RAG live » : la disponibilité d'un ouvrage cité doit provenir d'une lecture
        // EN DIRECT de la base (source [D1] « donnees-live-catalogue »), pas seulement de l'index.
        using var factory = new AssistantApiFactory();
        using var client = factory.CreateClient();
        var jeton = await CompteAsync(factory, client, "membre-live@assistant.test");
        var admin = await AdminAsync(factory, client, "admin-live@assistant.test");
        await ReindexerAsync(factory, admin);

        var resultat = await PoserQuestionAsync(client, jeton, "Quelle est la disponibilité actuelle de Dune ?");

        resultat.Sources.ShouldContain(s => s.Type == "donnees-live-catalogue" && s.Id == "D1");
        var sourceLive = resultat.Sources.First(s => s.Id == "D1");
        sourceLive.Extrait.ShouldContain("disponible", Case.Insensitive);
        sourceLive.Extrait.ShouldContain("Dune", Case.Insensitive);
    }

    [Fact]
    public async Task ConversationExposeLesMetadonneesDeGenerationSansPromptNiCle()
    {
        using var factory = new AssistantApiFactory();
        using var client = factory.CreateClient();
        var membre = await CompteAsync(factory, client, "membre-meta@assistant.test");
        var admin = await AdminAsync(factory, client, "admin-meta@assistant.test");
        await ReindexerAsync(factory, admin);

        var question = await PoserQuestionAsync(client, membre, "Parle-moi de Dune.");

        using var requete = new HttpRequestMessage(
            HttpMethod.Get, $"/api/assistant/conversations/{question.ConversationId}");
        requete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", membre);
        using var reponse = await client.SendAsync(requete, CancellationToken.None);
        reponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var detail = await reponse.Content
            .ReadFromJsonAsync<AssistantConversationDetail>(CancellationToken.None);
        detail.ShouldNotBeNull();

        var messageAssistant = detail.Messages.Single(message => message.Role == "assistant");
        messageAssistant.Fournisseur.ShouldBe("fake");
        messageAssistant.Modele.ShouldBe("fake-1");
        messageAssistant.JetonsEntree.ShouldBe(10);
        messageAssistant.JetonsSortie.ShouldBe(10);
        messageAssistant.LatenceMs.ShouldNotBeNull();
        messageAssistant.Contenu.ShouldNotContain("system", Case.Insensitive);
        messageAssistant.Contenu.ShouldNotContain("prompt", Case.Insensitive);

        var messageUtilisateur = detail.Messages.Single(message => message.Role == "utilisateur");
        messageUtilisateur.Fournisseur.ShouldBeNull();
        messageUtilisateur.Modele.ShouldBeNull();
        messageUtilisateur.JetonsEntree.ShouldBeNull();
    }

    [Fact]
    public async Task ConversationsSontPriveesParUtilisateur()
    {
        using var factory = new AssistantApiFactory();
        using var client = factory.CreateClient();
        var membreA = await CompteAsync(factory, client, "membre-b@assistant.test");
        var membreC = await CompteAsync(factory, client, "membre-c@assistant.test");
        var admin = await AdminAsync(factory, client, "admin-conv@assistant.test");
        await ReindexerAsync(factory, admin);

        var conversationId = (await PoserQuestionAsync(client, membreA, "Une question privée.")).ConversationId;

        using var requeteEtrangere = new HttpRequestMessage(
            HttpMethod.Get, $"/api/assistant/conversations/{conversationId}");
        requeteEtrangere.Headers.Authorization = new AuthenticationHeaderValue("Bearer", membreC);
        using var reponseEtrangere = await client.SendAsync(requeteEtrangere, CancellationToken.None);
        reponseEtrangere.StatusCode.ShouldBe(HttpStatusCode.NotFound);

        using var requeteLegitime = new HttpRequestMessage(
            HttpMethod.Get, $"/api/assistant/conversations/{conversationId}");
        requeteLegitime.Headers.Authorization = new AuthenticationHeaderValue("Bearer", membreA);
        using var reponseLegitime = await client.SendAsync(requeteLegitime, CancellationToken.None);
        reponseLegitime.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task PanneDesFournisseursRenvoieProblemDetails503()
    {
        using var factory = new SqliteApiFactory();
        using var client = factory.CreateClient();
        var jeton = await CompteAsync(factory, client, "membre-d@assistant.test");

        using var requete = new HttpRequestMessage(HttpMethod.Post, "/api/assistant/messages")
        {
            Content = JsonContent.Create(new AssistantQuestion { Message = "Question sans fournisseur." }),
        };
        requete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jeton);
        using var reponse = await client.SendAsync(requete, CancellationToken.None);

        reponse.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        var problem = await reponse.Content
            .ReadFromJsonAsync<Dictionary<string, System.Text.Json.JsonElement>>(CancellationToken.None)
            ;
        problem.ShouldNotBeNull();
        problem["status"].GetInt32().ShouldBe(503);
        problem["code"].GetString().ShouldBe("assistant-indisponible");
    }

    [Fact]
    public async Task SignalementEtAdministrationAssistant()
    {
        using var factory = new AssistantApiFactory();
        using var client = factory.CreateClient();
        var membre = await CompteAsync(factory, client, "membre-e@assistant.test");
        var admin = await AdminAsync(factory, client, "admin-a@assistant.test");
        await ReindexerAsync(factory, admin);
        var reponseAssistante = await PoserQuestionAsync(client, membre, "Une réponse à signaler.");
        var messageId = reponseAssistante.MessageId;
        messageId.ShouldNotBe(Guid.Empty);

        using var membreStats = new HttpRequestMessage(HttpMethod.Get, "/api/admin/assistant/statistiques");
        membreStats.Headers.Authorization = new AuthenticationHeaderValue("Bearer", membre);
        using var refus = await client.SendAsync(membreStats, CancellationToken.None);
        refus.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        using var requeteSignalement = new HttpRequestMessage(
            HttpMethod.Post, $"/api/assistant/messages/{messageId}/signaler")
        {
            Content = JsonContent.Create(new SignalementAssistantRequest { Motif = "Réponse inexacte au catalogue." }),
        };
        requeteSignalement.Headers.Authorization = new AuthenticationHeaderValue("Bearer", membre);
        using var signalement = await client.SendAsync(requeteSignalement, CancellationToken.None);
        signalement.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        using var requeteStats = new HttpRequestMessage(HttpMethod.Get, "/api/admin/assistant/statistiques");
        requeteStats.Headers.Authorization = new AuthenticationHeaderValue("Bearer", admin);
        using var stats = await client.SendAsync(requeteStats, CancellationToken.None);
        stats.StatusCode.ShouldBe(HttpStatusCode.OK);
        var indicateurs = await stats.Content
            .ReadFromJsonAsync<AssistantAdminStats>(CancellationToken.None)
            ;
        indicateurs.ShouldNotBeNull();
        indicateurs.SignalementsOuverts.ShouldBeGreaterThanOrEqualTo(1);

        using var requeteListe = new HttpRequestMessage(
            HttpMethod.Get, "/api/admin/assistant/signalements?statut=ouvert&page=1&taille=20");
        requeteListe.Headers.Authorization = new AuthenticationHeaderValue("Bearer", admin);
        using var liste = await client.SendAsync(requeteListe, CancellationToken.None);
        liste.StatusCode.ShouldBe(HttpStatusCode.OK);
        var signalements = await liste.Content
            .ReadFromJsonAsync<PagedResult<AssistantSignalementDto>>(CancellationToken.None)
            ;
        signalements.ShouldNotBeNull();
        signalements.Items.ShouldNotBeEmpty();
        var premier = signalements.Items[0];

        using var requeteTraitement = new HttpRequestMessage(
            HttpMethod.Post, $"/api/admin/assistant/signalements/{premier.Id}/traiter")
        {
            Content = JsonContent.Create(new TraiterSignalementRequest { Decision = "traite", Commentaire = "Vérifié." }),
        };
        requeteTraitement.Headers.Authorization = new AuthenticationHeaderValue("Bearer", admin);
        using var traitement = await client.SendAsync(requeteTraitement, CancellationToken.None);
        traitement.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task ReindexationEstReserveeAuxAdministrateursEtRemplitLIndex()
    {
        using var factory = new AssistantApiFactory();
        using var client = factory.CreateClient();
        var membre = await CompteAsync(factory, client, "membre-f@assistant.test");
        var admin = await AdminAsync(factory, client, "admin-b@assistant.test");

        using var requeteMembre = new HttpRequestMessage(HttpMethod.Post, "/api/admin/assistant/reindex");
        requeteMembre.Headers.Authorization = new AuthenticationHeaderValue("Bearer", membre);
        using var refus = await client.SendAsync(requeteMembre, CancellationToken.None);
        refus.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        using var requeteAdmin = new HttpRequestMessage(HttpMethod.Post, "/api/admin/assistant/reindex");
        requeteAdmin.Headers.Authorization = new AuthenticationHeaderValue("Bearer", admin);
        using var ok = await client.SendAsync(requeteAdmin, CancellationToken.None);
        ok.StatusCode.ShouldBe(HttpStatusCode.OK);
        var resultat = await ok.Content
            .ReadFromJsonAsync<AssistantReindexResultatDto>(CancellationToken.None)
            ;
        resultat.ShouldNotBeNull();
        resultat.ChunksMisAJour.ShouldBeGreaterThan(0);
    }

    private static async Task<string> CompteAsync(
        WebApplicationFactory<Program> factory,
        HttpClient client,
        string email)
    {
        using var inscription = await client.PostAsJsonAsync(
            "/api/auth/inscription",
            new { email, motDePasse = "Assistant1A", nom = "Membre", prenom = "Test" },
            CancellationToken.None);
        inscription.StatusCode.ShouldBe(HttpStatusCode.Created);

        using var connexion = await client.PostAsJsonAsync(
            "/api/auth/connexion",
            new { email, motDePasse = "Assistant1A" },
            CancellationToken.None);
        connexion.StatusCode.ShouldBe(HttpStatusCode.OK);
        var jetons = await connexion.Content
            .ReadFromJsonAsync<TokenResponse>(CancellationToken.None)
            ;
        return jetons!.AccessToken;
    }

    private static async Task<string> AdminAsync(
        WebApplicationFactory<Program> factory,
        HttpClient client,
        string email)
    {
        await CompteAsync(factory, client, email);
        using var scope = factory.Services.CreateScope();
        var utilisateurs = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var utilisateur = await utilisateurs.FindByEmailAsync(email);
        utilisateur.ShouldNotBeNull();
        (await utilisateurs.AddToRoleAsync(utilisateur, Roles.Admin)).Succeeded.ShouldBeTrue();

        // Nouvelle connexion : le JWT doit contenir le rôle Admin fraîchement ajouté.
        using var connexion = await client.PostAsJsonAsync(
            "/api/auth/connexion",
            new { email, motDePasse = "Assistant1A" },
            CancellationToken.None);
        connexion.StatusCode.ShouldBe(HttpStatusCode.OK);
        var jetons = await connexion.Content
            .ReadFromJsonAsync<TokenResponse>(CancellationToken.None);
        return jetons!.AccessToken;
    }

    private static async Task ReindexerAsync(WebApplicationFactory<Program> factory, string jetonAdmin)
    {
        using var client = factory.CreateClient();
        using var requete = new HttpRequestMessage(HttpMethod.Post, "/api/admin/assistant/reindex");
        requete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jetonAdmin);
        using var reponse = await client.SendAsync(requete, CancellationToken.None);
        reponse.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private static async Task<AssistantReponse> PoserQuestionAsync(HttpClient client, string jeton, string question)
    {
        using var requete = new HttpRequestMessage(HttpMethod.Post, "/api/assistant/messages")
        {
            Content = JsonContent.Create(new AssistantQuestion { Message = question }),
        };
        requete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jeton);
        using var reponse = await client.SendAsync(requete, CancellationToken.None);
        reponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var resultat = await reponse.Content
            .ReadFromJsonAsync<AssistantReponse>(CancellationToken.None)
            ;
        resultat.ShouldNotBeNull();
        return resultat;
    }

    [Theory]
    [InlineData("https://generativelanguage.googleapis.com/v1beta")]
    [InlineData("https://generativelanguage.googleapis.com/v1beta/")]
    public void ClientGeminiConserveLeSegmentV1BetaAvecOuSansSlashFinal(string baseUrl)
    {
        using var factory = new AssistantApiFactory(new Dictionary<string, string>
        {
            ["Assistant:GeminiBaseUrl"] = baseUrl,
        });
        using var client = factory.CreateClient();
        using var clientGemini = factory.Services
            .GetRequiredService<IHttpClientFactory>()
            .CreateClient("AssistantGemini");

        clientGemini.BaseAddress.ShouldNotBeNull();
        clientGemini.BaseAddress.AbsoluteUri.ShouldBe("https://generativelanguage.googleapis.com/v1beta/");
        new Uri(clientGemini.BaseAddress, "models/text-embedding-004:batchEmbedContents")
            .AbsoluteUri.ShouldBe("https://generativelanguage.googleapis.com/v1beta/models/text-embedding-004:batchEmbedContents");
    }

    [Theory]
    [InlineData("https://integrate.api.nvidia.com/v1")]
    [InlineData("https://integrate.api.nvidia.com/v1/")]
    public void ClientNvidiaConserveLeSegmentV1AvecOuSansSlashFinal(string baseUrl)
    {
        using var factory = new AssistantApiFactory(new Dictionary<string, string>
        {
            ["Assistant:NvidiaBaseUrl"] = baseUrl,
        });
        using var client = factory.CreateClient();
        using var clientNvidia = factory.Services
            .GetRequiredService<IHttpClientFactory>()
            .CreateClient("AssistantNvidia");

        clientNvidia.BaseAddress.ShouldNotBeNull();
        clientNvidia.BaseAddress.AbsoluteUri.ShouldBe("https://integrate.api.nvidia.com/v1/");
        new Uri(clientNvidia.BaseAddress, "chat/completions")
            .AbsoluteUri.ShouldBe("https://integrate.api.nvidia.com/v1/chat/completions");
    }

    /// <summary>Factory SQLite avec fournisseurs d'IA remplacés par des fakes déterministes.</summary>
    private sealed class AssistantApiFactory(IReadOnlyDictionary<string, string>? reglages = null)
        : WebApplicationFactory<Program>
    {
        private readonly string _databasePath = Path.Combine(
            Path.GetTempPath(),
            $"medialib-assistant-tests-{Guid.NewGuid():N}.db");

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
            builder.UseSetting("Smtp:Enabled", "false");
            if (reglages is not null)
            {
                foreach (var reglage in reglages)
                {
                    builder.UseSetting(reglage.Key, reglage.Value);
                }
            }
            builder.ConfigureLogging(logging => logging
                .AddSimpleConsole(options => options.SingleLine = true)
                .SetMinimumLevel(LogLevel.Error));
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IEmbeddingProvider>();
                services.AddSingleton<IEmbeddingProvider, FakeEmbeddingsIntegration>();
                services.RemoveAll<IChatCompletionProvider>();
                services.AddSingleton<IChatCompletionProvider, FakeChatIntegration>();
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

    private sealed class FakeEmbeddingsIntegration : IEmbeddingProvider
    {
        public Task<IReadOnlyList<float[]>> GenererAsync(
            IReadOnlyList<string> textes,
            EmbeddingUsage usage,
            CancellationToken ct = default)
        {
            IReadOnlyList<float[]> vecteurs = textes
                .Select(t => new float[] { Math.Max(1f, t.Length % 97), usage == EmbeddingUsage.Document ? 1f : 2f, 0f, 0f })
                .ToList();
            return Task.FromResult(vecteurs);
        }
    }

    private sealed class FakeChatIntegration : IChatCompletionProvider
    {
        public Task<ChatCompletionResponse> CompleterAsync(ChatCompletionRequest requete, CancellationToken ct = default)
        {
            var systeme = requete.Messages.FirstOrDefault(m => m.Role == "system");
            ArgumentNullException.ThrowIfNull(systeme);
            return Task.FromResult(new ChatCompletionResponse(
                "Réponse factice avec citation [S1].",
                "fake",
                "fake-1",
                10,
                10));
        }
    }
}
