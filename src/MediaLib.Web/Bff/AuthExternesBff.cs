namespace MediaLib.Web.Bff;

using System.Net.Http.Json;
using MediaLib.Shared.Dto;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

/// <summary>Réponse de démarrage de l'API (DTO local : Web ne référence pas Application).</summary>
public sealed record DemandeAutorisationExterneBff(string UrlAutorisation, string Etat);

/// <summary>
/// Routage navigateur des flux d'authentification externes (ADR 0020) :
/// - <c>/auth/external/{fournisseur}</c> : demande l'URL d'autorisation à l'API puis
///   redirige le navigateur vers le fournisseur.
/// - <c>/auth/external-callback</c> : rappel du fournisseur ; l'API échange code+state
///   côté serveur, le BFF crée la session (cookie HttpOnly) et redirige vers l'URL de
///   retour (validée locale par l'API).
/// </summary>
public static class AuthExternesBff
{
    public static IEndpointRouteBuilder MapAuthExternesBff(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.MapGet("/auth/external/{fournisseur}", async (
                string fournisseur,
                HttpContext context,
                IHttpClientFactory httpClientFactory,
                CancellationToken ct) =>
            {
                var urlRetour = context.Request.Query["urlRetour"].ToString();
                if (string.IsNullOrWhiteSpace(urlRetour) || !EstLocal(urlRetour))
                {
                    urlRetour = "/";
                }

                var client = httpClientFactory.CreateClient("MediaLibApi");
                var reponse = await client.GetAsync(
                    $"/api/auth/external/{Uri.EscapeDataString(fournisseur)}?urlRetour={Uri.EscapeDataString(urlRetour)}",
                    ct).ConfigureAwait(false);
                if (!reponse.IsSuccessStatusCode)
                {
                    return Results.Problem(
                        title: "Connexion externe indisponible",
                        detail: "Le fournisseur demandé n'est pas disponible.",
                        statusCode: StatusCodes.Status400BadRequest);
                }

                var demande = await reponse.Content
                    .ReadFromJsonAsync<DemandeAutorisationExterneBff>(ct)
                    .ConfigureAwait(false);
                if (string.IsNullOrWhiteSpace(demande?.UrlAutorisation))
                {
                    return Results.Problem(
                        title: "Connexion externe indisponible",
                        statusCode: StatusCodes.Status400BadRequest);
                }

                return Results.Redirect(demande.UrlAutorisation, permanent: false, preserveMethod: false);
            });

        app.MapGet("/auth/external-callback", async (
                HttpContext context,
                IHttpClientFactory httpClientFactory,
                BffApiService api,
                BffSessionService sessions,
                BffCookie cookie,
                CancellationToken ct) =>
            {
                var code = context.Request.Query["code"].ToString();
                var etat = context.Request.Query["state"].ToString();
                if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(etat))
                {
                    return Results.Redirect("/connexion?externe=echec");
                }

                var client = httpClientFactory.CreateClient("MediaLibApi");
                using var reponse = await client.PostAsJsonAsync(
                    "/api/auth/external/callback",
                    new { code, etat },
                    ct).ConfigureAwait(false);
                if (!reponse.IsSuccessStatusCode)
                {
                    return Results.Redirect("/connexion?externe=echec");
                }

                var resultat = await reponse.Content
                    .ReadFromJsonAsync<ResultatConnexionExterne>(ct)
                    .ConfigureAwait(false);
                if (resultat is null)
                {
                    return Results.Redirect("/connexion?externe=echec");
                }

                if (resultat.Mode == "liaison" || resultat.Jetons is null)
                {
                    return Results.Redirect(EstLocal(resultat.UrlRetour) ? resultat.UrlRetour : "/profil/securite");
                }

                var jetons = resultat.Jetons;
                ProfilDto? profil;
                try
                {
                    profil = await api.ObtenirProfilAsync(jetons.AccessToken, ct).ConfigureAwait(false);
                }
                catch (HttpRequestException)
                {
                    return Results.Redirect("/connexion?externe=echec");
                }

                if (profil is null)
                {
                    return Results.Redirect("/connexion?externe=echec");
                }

                var ancienSessionId = cookie.ReadSessionId(context);
                await sessions.RemoveAsync(ancienSessionId, ct).ConfigureAwait(false);
                var sessionId = await sessions.CreateAsync(jetons, profil, ct).ConfigureAwait(false);
                cookie.WriteSessionId(context, sessionId, jetons.RefreshTokenExpiration);
                context.Response.Headers.CacheControl = "no-store";

                var destination = EstLocal(resultat.UrlRetour) ? resultat.UrlRetour : "/";
                return Results.Redirect(destination, permanent: false, preserveMethod: false);
            });

        return app;
    }

    private static bool EstLocal(string url) =>
        url.StartsWith('/') && !url.StartsWith("//", StringComparison.Ordinal);
}
