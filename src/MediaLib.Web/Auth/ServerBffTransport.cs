using System.Net.Http.Headers;
using MediaLib.Web.Bff;
using MediaLib.Web.Client.Api;
using Microsoft.AspNetCore.Components.Authorization;

namespace MediaLib.Web.Auth;

/// <summary>
/// Transport utilisé par les composants rendus en mode Server. Il appelle l'API directement
/// depuis le serveur avec le jeton de la session BFF; aucun jeton ne transite par le navigateur.
/// </summary>
public sealed class ServerBffTransport(
    IHttpClientFactory httpClientFactory,
    BffSessionService sessions,
    AuthenticationStateProvider authenticationStateProvider)
    : IBffTransport
{
    public async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var sessionId = await GetSessionIdAsync(cancellationToken);
        var accessToken = await sessions.GetAccessTokenAsync(sessionId, cancellationToken);

        var client = httpClientFactory.CreateClient("MediaLibApi");
        var target = new Uri(client.BaseAddress!, request.RequestUri?.OriginalString ?? request.RequestUri?.ToString());
        using var upstream = new HttpRequestMessage(request.Method, target);

        if (request.Content is not null)
        {
            upstream.Content = await CloneContentAsync(request.Content, cancellationToken);
        }

        foreach (var header in request.Headers)
        {
            upstream.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        if (!string.IsNullOrWhiteSpace(accessToken))
        {
            upstream.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        return await client.SendAsync(upstream, cancellationToken);
    }

    private async Task<string?> GetSessionIdAsync(CancellationToken cancellationToken)
    {
        var state = await authenticationStateProvider.GetAuthenticationStateAsync();
        return (state.User.Identity as BffClaimsIdentity)?.SessionId;
    }

    private static async Task<HttpContent> CloneContentAsync(
        HttpContent content,
        CancellationToken cancellationToken)
    {
        await using var stream = await content.ReadAsStreamAsync(cancellationToken);
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, cancellationToken);
        var clone = new ByteArrayContent(buffer.ToArray());

        foreach (var header in content.Headers)
        {
            clone.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        return clone;
    }
}
