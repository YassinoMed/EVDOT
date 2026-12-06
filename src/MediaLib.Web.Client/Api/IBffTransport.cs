namespace MediaLib.Web.Client.Api;

/// <summary>
/// Transport same-origin utilisé par les clients typés. L'implémentation WASM traverse
/// le proxy /api du BFF; l'implémentation Server appelle l'API en conservant les jetons côté serveur.
/// </summary>
public interface IBffTransport
{
    Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken);
}
