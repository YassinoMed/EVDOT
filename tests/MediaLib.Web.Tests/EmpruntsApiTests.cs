namespace MediaLib.Web.Tests;

using System.Net;
using System.Text;
using MediaLib.Web.Client.Api;
using Shouldly;
using Xunit;

/// <summary>
/// Tests de régression du client typé <see cref="EmpruntsApi"/> : l'URL de liste doit toujours
/// commencer sa query string par « ? » (un « &amp; » en tête envoyait « /api/emprunts&amp;page=… »,
/// interprété comme un autre chemin → 401/500 → « La requête n'a pas pu être traitée »).
/// </summary>
public sealed class EmpruntsApiTests
{
    private sealed class TransportCapture : IBffTransport
    {
        public string? UrlDemandee { get; private set; }

        public Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            UrlDemandee = request.RequestUri?.OriginalString;
            const string json = """{"items":[],"page":1,"taille":20,"total":0}""";
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json"),
            });
        }
    }

    [Fact]
    public async Task ListerAsyncSansFiltreEnRetardUtiliseUnPointDInterrogationAvantLaQueryString()
    {
        var transport = new TransportCapture();
        var api = new EmpruntsApi(transport);

        var page = await api.ListerAsync(uniquementEnRetard: false, page: 1, taille: 20);

        transport.UrlDemandee.ShouldBe("/api/emprunts?page=1&taille=20");
        page.Total.ShouldBe(0);
        page.Items.ShouldBeEmpty();
    }

    [Fact]
    public async Task ListerAsyncAvecFiltreEnRetardConserveLeParametreEnRetard()
    {
        var transport = new TransportCapture();
        var api = new EmpruntsApi(transport);

        await api.ListerAsync(uniquementEnRetard: true, page: 2, taille: 10);

        transport.UrlDemandee.ShouldBe("/api/emprunts?enRetard=true&page=2&taille=10");
    }
}
