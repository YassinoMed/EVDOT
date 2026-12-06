using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MediaLib.Shared.Dto;

namespace MediaLib.Web.Bff;

public sealed class BffApiService(
    IHttpClientFactory httpClientFactory,
    BffSessionService sessionService)
{
    private const string HttpClientName = "MediaLibApi";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<TokenResponse> ConnexionAsync(
        ConnexionRequest demande,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(demande);

        var client = httpClientFactory.CreateClient(HttpClientName);
        using var response = await client.PostAsJsonAsync(
            "/api/auth/connexion",
            demande,
            JsonOptions,
            cancellationToken);

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<TokenResponse>(JsonOptions, cancellationToken)
            ?? throw new JsonException("La réponse d'authentification est invalide.");
    }

    public async Task<ProfilDto?> ObtenirProfilAsync(
        string accessToken,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(accessToken);

        var client = httpClientFactory.CreateClient(HttpClientName);
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/moi");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

        using var response = await client.SendAsync(request, cancellationToken);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ProfilDto>(JsonOptions, cancellationToken);
    }

    public async Task<ProfilDto?> ObtenirProfilPourSessionAsync(
        string? sessionId,
        bool forceRefresh,
        CancellationToken cancellationToken)
    {
        if (forceRefresh)
        {
            var refreshedToken = await sessionService.RefreshAsync(sessionId, force: true, cancellationToken);
            return string.IsNullOrWhiteSpace(refreshedToken)
                ? null
                : await ObtenirProfilAsync(refreshedToken, cancellationToken);
        }

        var accessToken = await sessionService.GetAccessTokenAsync(sessionId, cancellationToken);
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            return null;
        }

        var profil = await ObtenirProfilAsync(accessToken, cancellationToken);
        if (profil is not null)
        {
            return profil;
        }

        var retriedToken = await sessionService.RefreshAsync(sessionId, force: true, cancellationToken);
        return string.IsNullOrWhiteSpace(retriedToken)
            ? null
            : await ObtenirProfilAsync(retriedToken, cancellationToken);
    }

    public async Task DeconnexionAsync(
        string? sessionId,
        CancellationToken cancellationToken)
    {
        var accessToken = await sessionService.GetAccessTokenAsync(sessionId, cancellationToken);
        if (!string.IsNullOrWhiteSpace(accessToken))
        {
            var client = httpClientFactory.CreateClient(HttpClientName);
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/deconnexion");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

            try
            {
                using var response = await client.SendAsync(request, cancellationToken);
            }
            catch (HttpRequestException)
            {
                // La session locale est supprimée dans tous les cas.
            }
        }

        await sessionService.RemoveAsync(sessionId, cancellationToken);
    }
}
