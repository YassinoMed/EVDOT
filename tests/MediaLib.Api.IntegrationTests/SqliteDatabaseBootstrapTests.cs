namespace MediaLib.Api.IntegrationTests;

using System.Net;
using System.Net.Http.Json;
using MediaLib.Shared.Dto;
using Shouldly;
using Xunit;

public sealed class SqliteDatabaseBootstrapTests
{
    [Fact]
    public async Task LApiSqliteDemarreAvecSchemaSeedCatalogueEtReadinessVerte()
    {
        using var factory = new SqliteApiFactory();
        using var client = factory.CreateClient();

        var readiness = await client.GetAsync("/health/ready", CancellationToken.None);
        readiness.StatusCode.ShouldBe(HttpStatusCode.OK);

        var livres = await client.GetFromJsonAsync<PagedResult<LivreResume>>(
            "/api/livres",
            CancellationToken.None);

        livres.ShouldNotBeNull();
        livres.Total.ShouldBe(30);
        livres.Items.ShouldNotBeEmpty();
    }
}
