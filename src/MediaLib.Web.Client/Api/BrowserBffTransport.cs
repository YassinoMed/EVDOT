using System.Net.Http.Headers;
using System.Text.Json;

namespace MediaLib.Web.Client.Api;

/// <summary>
/// Transport navigateur du BFF. Le cookie de session est envoyé automatiquement par
/// fetch same-origin et le jeton anti-CSRF est ajouté à chaque mutation.
/// </summary>
public sealed class BrowserBffTransport(HttpClient httpClient) : IBffTransport, IDisposable
{
    public const string AntiforgeryHeaderName = "RequestVerificationToken";

    private readonly SemaphoreSlim _tokenGate = new(1, 1);
    private string? _requestToken;

    public async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (IsMutation(request.Method))
        {
            var token = await GetRequestTokenAsync(cancellationToken);
            request.Headers.Remove(AntiforgeryHeaderName);
            request.Headers.Add(AntiforgeryHeaderName, token);
        }

        return await httpClient.SendAsync(request, cancellationToken);
    }

    private async Task<string> GetRequestTokenAsync(CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(_requestToken))
        {
            return _requestToken;
        }

        await _tokenGate.WaitAsync(cancellationToken);
        try
        {
            if (!string.IsNullOrWhiteSpace(_requestToken))
            {
                return _requestToken;
            }

            using var requestMessage = new HttpRequestMessage(HttpMethod.Get, "/bff/csrf");
            requestMessage.Headers.CacheControl = new CacheControlHeaderValue { NoCache = true };

            using var response = await httpClient.SendAsync(requestMessage, cancellationToken);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

            if (!document.RootElement.TryGetProperty("requestToken", out var tokenElement)
                || tokenElement.ValueKind != JsonValueKind.String
                || string.IsNullOrWhiteSpace(tokenElement.GetString()))
            {
                throw new InvalidOperationException("Le jeton anti-CSRF n'a pas été fourni par le BFF.");
            }

            var requestToken = tokenElement.GetString();
            if (string.IsNullOrWhiteSpace(requestToken))
            {
                throw new InvalidOperationException("Le jeton anti-CSRF n'a pas été fourni par le BFF.");
            }

            _requestToken = requestToken;
            return requestToken;
        }
        finally
        {
            _tokenGate.Release();
        }
    }

    public void Dispose()
    {
        _tokenGate.Dispose();
    }

    private static bool IsMutation(HttpMethod method) =>
        method == HttpMethod.Post
        || method == HttpMethod.Put
        || method == HttpMethod.Patch
        || method == HttpMethod.Delete;
}
