namespace MediaLib.Api.IntegrationTests;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;

public sealed class SqliteApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databasePath = Path.Combine(
        Path.GetTempPath(),
        $"medialib-tests-{Guid.NewGuid():N}.db");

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
        // Source ajoutée APRÈS les User Secrets (qui ont priorité sur UseSetting) :
        // les tests doivent rester déterministes même si une vraie clé NVIDIA/Gemini
        // est présente dans le secret store local du développeur — aucun appel réseau
        // réel ne doit partir d'un test.
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["Assistant:Active"] = "true",
                ["Assistant:GeminiApiKey"] = "",
                ["Assistant:NvidiaApiKey"] = "",
                ["Assistant:GeminiBaseUrl"] = "https://127.0.0.1:1",
                ["Assistant:NvidiaBaseUrl"] = "https://127.0.0.1:1",
                ["Smtp:Enabled"] = "false",
            }));
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (!disposing)
        {
            return;
        }

        SqliteConnection.ClearAllPools();
        if (File.Exists(_databasePath))
        {
            File.Delete(_databasePath);
        }
    }
}
