using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using MediaLib.Shared.Dto;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.Extensions.Primitives;

namespace MediaLib.Web.Bff;

public sealed class BffProxy(
    IHttpClientFactory httpClientFactory,
    BffSessionService sessions,
    BffCookie cookie,
    IAntiforgery antiforgery)
{
    private const string HttpClientName = "MediaLibApi";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task ForwardAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (IsTokenEndpoint(context.Request.Path))
        {
            await WriteProblemAsync(
                context,
                StatusCodes.Status404NotFound,
                "Route d'authentification indisponible",
                "Utilisez /bff/login pour vous connecter.");
            return;
        }

        if (IsMutation(context.Request.Method) && !await IsValidAsync(context))
        {
            await WriteProblemAsync(
                context,
                StatusCodes.Status400BadRequest,
                "Requête anti-CSRF invalide",
                "Actualisez la page puis réessayez.");
            return;
        }

        var sessionId = cookie.ReadSessionId(context);
        var accessToken = await sessions.GetAccessTokenAsync(sessionId, context.RequestAborted);
        var body = await ReadBodyAsync(context, context.RequestAborted);

        try
        {
            var response = await SendAsync(
                context,
                body,
                accessToken,
                context.RequestAborted);

            if (response.StatusCode == HttpStatusCode.Unauthorized
                && !string.IsNullOrWhiteSpace(sessionId)
                && !string.IsNullOrWhiteSpace(accessToken))
            {
                response.Dispose();
                var refreshedToken = await sessions.RefreshAsync(
                    sessionId,
                    force: true,
                    context.RequestAborted);

                if (!string.IsNullOrWhiteSpace(refreshedToken))
                {
                    response = await SendAsync(
                        context,
                        body,
                        refreshedToken,
                        context.RequestAborted);
                }
                else
                {
                    response = new HttpResponseMessage(HttpStatusCode.Unauthorized);
                }
            }

            // Après une modification du profil, le profil mis en cache dans la session BFF
            // est rafraîchi pour que les claims (nom, e-mail affichés) suivent immédiatement.
            byte[]? corpsProfil = null;
            if (response.IsSuccessStatusCode && IsProfileUpdateRequest(context.Request))
            {
                corpsProfil = await response.Content.ReadAsByteArrayAsync(context.RequestAborted);
                await TryUpdateSessionProfileAsync(sessionId, corpsProfil, context.RequestAborted);
            }

            await CopyResponseAsync(context, response, corpsProfil);
        }
        catch (HttpRequestException)
        {
            await WriteProblemAsync(
                context,
                StatusCodes.Status502BadGateway,
                "API indisponible",
                "Le service MediaLib n'a pas pu être contacté.");
        }
        catch (TaskCanceledException) when (!context.RequestAborted.IsCancellationRequested)
        {
            await WriteProblemAsync(
                context,
                StatusCodes.Status504GatewayTimeout,
                "API indisponible",
                "Le service MediaLib n'a pas répondu à temps.");
        }
    }

    private async Task<HttpResponseMessage> SendAsync(
        HttpContext context,
        byte[] body,
        string? accessToken,
        CancellationToken cancellationToken)
    {
        var client = httpClientFactory.CreateClient(HttpClientName);
        var target = new Uri(client.BaseAddress!, $"{context.Request.Path}{context.Request.QueryString}");
        using var request = new HttpRequestMessage(HttpMethod.Parse(context.Request.Method), target);

        if (body.Length > 0)
        {
            request.Content = new ByteArrayContent(body);
            if (context.Request.ContentType is not null)
            {
                request.Content.Headers.ContentType = MediaTypeHeaderValue.Parse(context.Request.ContentType);
            }
        }

        if (context.Request.Headers.TryGetValue("Accept", out var accept)
            && !StringValues.IsNullOrEmpty(accept))
        {
            // Forward the raw header: browsers send a comma-separated list
            // (image/jxl,image/avif,...), which MediaTypeWithQualityHeaderValue.Parse
            // rejects for the whole value and used to turn every image request into a 500.
            request.Headers.TryAddWithoutValidation("Accept", accept.ToArray());
        }

        if (!string.IsNullOrWhiteSpace(accessToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        return await client.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);
    }

    private static async Task<byte[]> ReadBodyAsync(
        HttpContext context,
        CancellationToken cancellationToken)
    {
        if (context.Request.ContentLength == 0)
        {
            return [];
        }

        await using var buffer = new MemoryStream();
        await context.Request.Body.CopyToAsync(buffer, cancellationToken);
        return buffer.ToArray();
    }

    private async Task TryUpdateSessionProfileAsync(
        string? sessionId,
        byte[] body,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
        {
            return;
        }

        try
        {
            var profil = JsonSerializer.Deserialize<ProfilDto>(body, JsonOptions);
            if (profil is not null)
            {
                await sessions.UpdateProfileAsync(sessionId, profil, cancellationToken);
            }
        }
        catch (JsonException)
        {
            // Corps inattendu : la réponse est simplement recopiée sans mise à jour de session.
        }
    }

    private static bool IsProfileUpdateRequest(HttpRequest request) =>
        HttpMethods.IsPut(request.Method)
        && request.Path.StartsWithSegments("/api/compte/profil", StringComparison.OrdinalIgnoreCase);

    private static async Task CopyResponseAsync(
        HttpContext context,
        HttpResponseMessage response,
        byte[]? preReadBody = null)
    {
        using (response)
        {
            context.Response.StatusCode = (int)response.StatusCode;
            context.Response.Headers.CacheControl = response.Headers.CacheControl?.ToString();

            foreach (var header in response.Headers)
            {
                if (!IsHopByHopHeader(header.Key))
                {
                    context.Response.Headers[header.Key] = new StringValues(header.Value.ToArray());
                }
            }

            foreach (var header in response.Content.Headers)
            {
                if (!IsHopByHopHeader(header.Key)
                    && !string.Equals(header.Key, "Content-Length", StringComparison.OrdinalIgnoreCase))
                {
                    context.Response.Headers[header.Key] = new StringValues(header.Value.ToArray());
                }
            }

            if (preReadBody is not null)
            {
                await context.Response.Body.WriteAsync(preReadBody, context.RequestAborted);
            }
            else
            {
                await response.Content.CopyToAsync(context.Response.Body, context.RequestAborted);
            }
        }
    }

    private async Task<bool> IsValidAsync(HttpContext context)
    {
        try
        {
            await antiforgery.ValidateRequestAsync(context);
            return true;
        }
        catch (AntiforgeryValidationException)
        {
            return false;
        }
    }

    private static bool IsMutation(string method) =>
        HttpMethods.IsPost(method)
        || HttpMethods.IsPut(method)
        || HttpMethods.IsPatch(method)
        || HttpMethods.IsDelete(method);

    private static bool IsTokenEndpoint(PathString path) =>
        path.StartsWithSegments("/api/auth/connexion", StringComparison.OrdinalIgnoreCase)
        || path.StartsWithSegments("/api/auth/refresh", StringComparison.OrdinalIgnoreCase)
        || path.StartsWithSegments("/api/auth/deconnexion", StringComparison.OrdinalIgnoreCase);

    private static bool IsHopByHopHeader(string name) =>
        name.Equals("Connection", StringComparison.OrdinalIgnoreCase)
        || name.Equals("Keep-Alive", StringComparison.OrdinalIgnoreCase)
        || name.Equals("Proxy-Authenticate", StringComparison.OrdinalIgnoreCase)
        || name.Equals("Proxy-Authorization", StringComparison.OrdinalIgnoreCase)
        || name.Equals("Set-Cookie", StringComparison.OrdinalIgnoreCase)
        || name.Equals("TE", StringComparison.OrdinalIgnoreCase)
        || name.Equals("Trailer", StringComparison.OrdinalIgnoreCase)
        || name.Equals("Transfer-Encoding", StringComparison.OrdinalIgnoreCase)
        || name.Equals("Upgrade", StringComparison.OrdinalIgnoreCase);

    private static async Task WriteProblemAsync(
        HttpContext context,
        int statusCode,
        string title,
        string detail)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsJsonAsync(
            new
            {
                type = $"https://medialib.local/problemes/{statusCode}",
                title,
                status = statusCode,
                detail,
                traceId = context.TraceIdentifier,
            },
            context.RequestAborted);
    }
}
