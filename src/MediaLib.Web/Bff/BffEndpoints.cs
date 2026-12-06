using MediaLib.Shared.Dto;
using Microsoft.AspNetCore.Antiforgery;

namespace MediaLib.Web.Bff;

public static class BffEndpoints
{
    public static IEndpointRouteBuilder MapBffEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var groupe = endpoints.MapGroup("/bff").WithTags("BFF");

        groupe.MapGet("/csrf", (HttpContext context, IAntiforgery antiforgery) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return antiforgery.GetAndStoreTokens(context);
        });

        groupe.MapPost("/login", async (
            HttpContext context,
            ConnexionRequest demande,
            IHttpClientFactory httpClientFactory,
            BffApiService api,
            BffSessionService sessions,
            BffCookie cookie,
            IAntiforgery antiforgery,
            CancellationToken cancellationToken) =>
        {
            if (!await IsValidAsync(context, antiforgery))
            {
                return Results.Problem(
                    title: "Requête anti-CSRF invalide",
                    detail: "Actualisez la page puis réessayez.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            HttpResponseMessage? response = null;
            TokenResponse tokens;
            try
            {
                var client = httpClientFactory.CreateClient("MediaLibApi");
                response = await client.PostAsJsonAsync(
                    "/api/auth/connexion",
                    demande,
                    cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    return await CopyProblemAsync(response, cancellationToken);
                }

                tokens = await response.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken)
                    ?? throw new InvalidOperationException("Réponse d'authentification invalide.");
            }
            catch (HttpRequestException)
            {
                return Results.Problem(
                    title: "Service d'authentification indisponible",
                    statusCode: StatusCodes.Status502BadGateway);
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return Results.Problem(
                    title: "Service d'authentification indisponible",
                    statusCode: StatusCodes.Status504GatewayTimeout);
            }
            finally
            {
                response?.Dispose();
            }

            ProfilDto? profil;
            try
            {
                profil = await api.ObtenirProfilAsync(tokens.AccessToken, cancellationToken);
            }
            catch (HttpRequestException)
            {
                return Results.Problem(
                    title: "Profil utilisateur indisponible",
                    statusCode: StatusCodes.Status502BadGateway);
            }

            if (profil is null)
            {
                return Results.Problem(
                    title: "Authentification échouée",
                    detail: "Identifiants invalides.",
                    statusCode: StatusCodes.Status401Unauthorized);
            }

            var ancienSessionId = cookie.ReadSessionId(context);
            await sessions.RemoveAsync(ancienSessionId, cancellationToken);

            var sessionId = await sessions.CreateAsync(tokens, profil, cancellationToken);
            cookie.WriteSessionId(context, sessionId, tokens.RefreshTokenExpiration);
            context.Response.Headers.CacheControl = "no-store";

            return Results.Ok(profil);
        });

        groupe.MapGet("/user", async (
            HttpContext context,
            BffApiService api,
            BffSessionService sessions,
            BffCookie cookie,
            CancellationToken cancellationToken) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            var sessionId = cookie.ReadSessionId(context);
            if (string.IsNullOrWhiteSpace(sessionId))
            {
                return Results.Problem(
                    title: "Non authentifié",
                    statusCode: StatusCodes.Status401Unauthorized);
            }

            try
            {
                var profil = await api.ObtenirProfilPourSessionAsync(
                    sessionId,
                    forceRefresh: false,
                    cancellationToken);

                if (profil is null)
                {
                    await sessions.RemoveAsync(sessionId, cancellationToken);
                    cookie.DeleteSessionId(context);
                    return Results.Problem(
                        title: "Session expirée",
                        detail: "La session a expiré. Reconnectez-vous.",
                        statusCode: StatusCodes.Status401Unauthorized);
                }

                return Results.Ok(profil);
            }
            catch (HttpRequestException)
            {
                return Results.Problem(
                    title: "Service d'authentification indisponible",
                    statusCode: StatusCodes.Status502BadGateway);
            }
        });

        groupe.MapPost("/logout", async (
            HttpContext context,
            BffApiService api,
            BffSessionService sessions,
            BffCookie cookie,
            IAntiforgery antiforgery,
            CancellationToken cancellationToken) =>
        {
            if (!await IsValidAsync(context, antiforgery))
            {
                return Results.Problem(
                    title: "Requête anti-CSRF invalide",
                    detail: "Actualisez la page puis réessayez.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            var sessionId = cookie.ReadSessionId(context);
            await api.DeconnexionAsync(sessionId, cancellationToken);
            await sessions.RemoveAsync(sessionId, cancellationToken);
            cookie.DeleteSessionId(context);
            context.Response.Headers.CacheControl = "no-store";

            return Results.NoContent();
        });

        return endpoints;
    }

    private static async Task<bool> IsValidAsync(
        HttpContext context,
        IAntiforgery antiforgery)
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

    private static async Task<IResult> CopyProblemAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(body))
        {
            return Results.Problem(
                title: "Authentification impossible",
                statusCode: (int)response.StatusCode);
        }

        return Results.Content(
            body,
            response.Content.Headers.ContentType?.ToString() ?? "application/problem+json",
            statusCode: (int)response.StatusCode);
    }
}
