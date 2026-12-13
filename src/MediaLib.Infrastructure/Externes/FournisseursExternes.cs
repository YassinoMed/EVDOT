namespace MediaLib.Infrastructure.Externes;

using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using MediaLib.Application.Ports;
using MediaLib.Domain;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

/// <summary>
/// Implémentation des fournisseurs externes (ADR 0020) :
/// - Google : OIDC authorization code + PKCE (S256), validation du id_token
///   (signature via découverte OIDC, issuer, audience, durée, nonce).
/// - GitHub : OAuth 2.0 authorization code (PKCE non supporté par les OAuth Apps),
///   jeton d'accès échangé côté serveur et jamais persisté ; e-mail primaire
///   <b>vérifié</b> obligatoire via l'API GitHub.
/// </summary>
public sealed class FournisseursExternes(
    IHttpClientFactory httpClientFactory,
    IEtatOauthStore etatStore,
    IOptions<OptionsExternes> optionsAccessor,
    IClock clock) : IFournisseursExternes
{
    private static readonly ErreurMetier FournisseurNonConfigure = new(
        "fournisseur-non-configure",
        "Fournisseur non configuré",
        "L'authentification externe n'est pas disponible pour ce fournisseur.",
        503);

    private static readonly ErreurMetier EtatInvalide = new(
        "etat-oauth-invalide",
        "État invalide",
        "La demande d'authentification a expiré ou est invalide.",
        400);

    private static readonly ErreurMetier EchangeEchoue = new(
        "authentification-externe-echouee",
        "Authentification externe échouée",
        "Le fournisseur n'a pas validé la demande. Réessayez.",
        401);

    private static readonly ErreurMetier EmailNonVerifie = new(
        "email-non-verifie",
        "E-mail non vérifié",
        "Votre fournisseur n'a pas confirmé votre adresse e-mail : impossible de créer le compte.",
        400);

    public bool EstConfigure(string fournisseur)
    {
        var options = optionsAccessor.Value;
        return fournisseur switch
        {
            "google" => !string.IsNullOrWhiteSpace(options.Google.ClientId)
                && !string.IsNullOrWhiteSpace(options.Google.ClientSecret),
            "github" => !string.IsNullOrWhiteSpace(options.GitHub.ClientId)
                && !string.IsNullOrWhiteSpace(options.GitHub.ClientSecret),
            _ => false,
        };
    }

    public async Task<Resultat<DemandeAutorisationExterne>> DemarrerAsync(
        string fournisseur,
        string urlRetour,
        CancellationToken ct = default)
        => await DemarrerInterneAsync(fournisseur, mode: "connexion", utilisateurId: null, urlRetour, ct)
            .ConfigureAwait(false);

    public async Task<Resultat<DemandeAutorisationExterne>> DemarrerLiaisonAsync(
        string fournisseur,
        string utilisateurId,
        string urlRetour,
        CancellationToken ct = default)
        => await DemarrerInterneAsync(fournisseur, mode: "liaison", utilisateurId, urlRetour, ct)
            .ConfigureAwait(false);

    public async Task<Resultat<RappelExterne>> TerminerAsync(
        string code,
        string etat,
        CancellationToken ct = default)
    {
        var etatOauth = await etatStore.ConsommerAsync(etat, ct).ConfigureAwait(false);
        if (etatOauth is null)
        {
            return Resultat<RappelExterne>.Echec(EtatInvalide);
        }

        var identite = etatOauth.Fournisseur switch
        {
            "google" => await TerminerGoogleAsync(code, etatOauth, ct).ConfigureAwait(false),
            "github" => await TerminerGitHubAsync(code, etatOauth, ct).ConfigureAwait(false),
            _ => Resultat<IdentiteExterne>.Echec(EtatInvalide),
        };

        if (!identite.EstSucces)
        {
            return Resultat<RappelExterne>.Echec(identite.Erreur!);
        }

        return Resultat<RappelExterne>.Succes(
            new RappelExterne(identite.Valeur!, etatOauth.Mode, etatOauth.UtilisateurId, etatOauth.UrlRetour));
    }

    // ---- Démarrage ----

    private async Task<Resultat<DemandeAutorisationExterne>> DemarrerInterneAsync(
        string fournisseur,
        string mode,
        string? utilisateurId,
        string urlRetour,
        CancellationToken ct)
    {
        if (!EstConfigure(fournisseur))
        {
            return Resultat<DemandeAutorisationExterne>.Echec(FournisseurNonConfigure);
        }

        var etat = Aleatoire(32);
        var expire = clock.UtcNow.AddMinutes(optionsAccessor.Value.DureeEtatMinutes);
        var redirectUri = RedirectUri();

        string urlAutorisation;
        var codeVerificateur = string.Empty;
        var nonce = string.Empty;
        switch (fournisseur)
        {
            case "google":
                {
                    nonce = Aleatoire(24);
                    codeVerificateur = Aleatoire(48);
                    var challenge = Base64Url(SHA256.HashData(Encoding.UTF8.GetBytes(codeVerificateur)));
                    var options = optionsAccessor.Value.Google;
                    urlAutorisation = "https://accounts.google.com/o/oauth2/v2/auth"
                        + $"?client_id={Uri.EscapeDataString(options.ClientId)}"
                        + $"&redirect_uri={Uri.EscapeDataString(redirectUri)}"
                        + "&response_type=code"
                        + "&scope=" + Uri.EscapeDataString("openid profile email")
                        + $"&state={Uri.EscapeDataString(etat)}"
                        + $"&nonce={Uri.EscapeDataString(nonce)}"
                        + $"&code_challenge={Uri.EscapeDataString(challenge)}"
                        + "&code_challenge_method=S256";
                    break;
                }

            case "github":
                {
                    var options = optionsAccessor.Value.GitHub;
                    urlAutorisation = "https://github.com/login/oauth/authorize"
                        + $"?client_id={Uri.EscapeDataString(options.ClientId)}"
                        + $"&redirect_uri={Uri.EscapeDataString(redirectUri)}"
                        + "&scope=" + Uri.EscapeDataString("read:user user:email")
                        + $"&state={Uri.EscapeDataString(etat)}";
                    break;
                }

            default:
                return Resultat<DemandeAutorisationExterne>.Echec(EtatInvalide);
        }

        await etatStore.EnregistrerAsync(
            etat,
            new EtatOauth(fournisseur, mode, utilisateurId, codeVerificateur, nonce, urlRetour, expire),
            ct).ConfigureAwait(false);
        return Resultat<DemandeAutorisationExterne>.Succes(new DemandeAutorisationExterne(urlAutorisation, etat));
    }

    // ---- Google : échange + validation OIDC du id_token ----

    private async Task<Resultat<IdentiteExterne>> TerminerGoogleAsync(
        string code,
        EtatOauth etatOauth,
        CancellationToken ct)
    {
        var options = optionsAccessor.Value.Google;
        var client = httpClientFactory.CreateClient("ExterneGoogle");
        using var requete = new HttpRequestMessage(HttpMethod.Post, "oauth2/v4/token")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["code"] = code,
                ["client_id"] = options.ClientId,
                ["client_secret"] = options.ClientSecret,
                ["code_verifier"] = etatOauth.CodeVerificateur,
                ["grant_type"] = "authorization_code",
                ["redirect_uri"] = RedirectUri(),
            }),
        };
        using var reponse = await client.SendAsync(requete, ct).ConfigureAwait(false);
        if (!reponse.IsSuccessStatusCode)
        {
            return Resultat<IdentiteExterne>.Echec(EchangeEchoue);
        }

        var jetons = await reponse.Content
            .ReadFromJsonAsync<GoogleTokenResponse>(JsonOptions, ct)
            .ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(jetons?.IdToken))
        {
            return Resultat<IdentiteExterne>.Echec(EchangeEchoue);
        }

        var claims = await ValiderIdTokenGoogleAsync(jetons.IdToken, options.ClientId, ct).ConfigureAwait(false);
        if (claims is null)
        {
            return Resultat<IdentiteExterne>.Echec(EchangeEchoue);
        }

        var email = claims.TryGetValue("email", out var valeurEmail) ? valeurEmail : null;
        var emailVerifie = claims.TryGetValue("email_verified", out var valeurVerifie)
            && (string.Equals(valeurVerifie, "true", StringComparison.OrdinalIgnoreCase)
                || valeurVerifie == "1");
        var sous = claims.TryGetValue("sub", out var valeurSub) ? valeurSub : null;
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(sous) || !emailVerifie)
        {
            return Resultat<IdentiteExterne>.Echec(EmailNonVerifie);
        }

        if (!string.Equals(etatOauth.Nonce, claims.GetValueOrDefault("nonce"), StringComparison.Ordinal))
        {
            // Nonce du id_token différent de celui de l'état : rejeu / injection.
            return Resultat<IdentiteExterne>.Echec(EtatInvalide);
        }

        claims.TryGetValue("name", out var nom);
        claims.TryGetValue("given_name", out var prenom);
        return Resultat<IdentiteExterne>.Succes(
            new IdentiteExterne("google", sous, email, true, nom, prenom));
    }

    private async Task<IReadOnlyDictionary<string, string>?> ValiderIdTokenGoogleAsync(
        string idToken,
        string audience,
        CancellationToken ct)
    {
        try
        {
            var client = httpClientFactory.CreateClient("ExterneGoogle");
            var gestionnaire = new ConfigurationManager<OpenIdConnectConfiguration>(
                "https://accounts.google.com/.well-known/openid-configuration",
                new OpenIdConnectConfigurationRetriever(),
                new HttpDocumentRetriever(client) { RequireHttps = true });

            var validateur = new JsonWebTokenHandler();
            var parametres = new TokenValidationParameters
            {
                ValidIssuer = "https://accounts.google.com",
                ValidAudiences = [audience],
                IssuerSigningKeyResolver = (_, _, _, _) =>
                    gestionnaire.GetConfigurationAsync(ct).ConfigureAwait(false)
                        .GetAwaiter()
                        .GetResult()
                        .SigningKeys,
                ValidateLifetime = true,
                ValidateIssuer = true,
                ValidateAudience = true,
                RequireSignedTokens = true,
            };
            var resultat = await validateur.ValidateTokenAsync(idToken, parametres).ConfigureAwait(false);
            if (!resultat.IsValid || resultat.ClaimsIdentity is null)
            {
                return null;
            }

            return resultat.ClaimsIdentity.Claims
                .GroupBy(claim => claim.Type)
                .ToDictionary(groupe => groupe.Key, groupe => groupe.First().Value, StringComparer.Ordinal);
        }
        catch (Exception exception) when (exception is SecurityTokenException or InvalidOperationException or TaskCanceledException)
        {
            return null;
        }
    }

    // ---- GitHub : échange + profil + e-mail primaire vérifié ----

    private async Task<Resultat<IdentiteExterne>> TerminerGitHubAsync(
        string code,
        EtatOauth etatOauth,
        CancellationToken ct)
    {
        var options = optionsAccessor.Value.GitHub;
        var client = httpClientFactory.CreateClient("ExterneGithub");
        using var requete = new HttpRequestMessage(HttpMethod.Post, "login/oauth/access_token")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["code"] = code,
                ["client_id"] = options.ClientId,
                ["client_secret"] = options.ClientSecret,
                ["redirect_uri"] = RedirectUri(),
                ["grant_type"] = "authorization_code",
            }),
        };
        requete.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        using var reponse = await client.SendAsync(requete, ct).ConfigureAwait(false);
        if (!reponse.IsSuccessStatusCode)
        {
            return Resultat<IdentiteExterne>.Echec(EchangeEchoue);
        }

        var jetons = await reponse.Content
            .ReadFromJsonAsync<GitHubTokenResponse>(JsonOptions, ct)
            .ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(jetons?.AccessToken))
        {
            return Resultat<IdentiteExterne>.Echec(EchangeEchoue);
        }

        var api = httpClientFactory.CreateClient("ExterneGithubApi");
        api.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jetons.AccessToken);
        api.DefaultRequestHeaders.UserAgent.ParseAdd("MediaLib");

        using var reponseProfil = await api.GetAsync("user", ct).ConfigureAwait(false);
        if (!reponseProfil.IsSuccessStatusCode)
        {
            return Resultat<IdentiteExterne>.Echec(EchangeEchoue);
        }

        var profil = await reponseProfil.Content
            .ReadFromJsonAsync<GitHubProfilResponse>(JsonOptions, ct)
            .ConfigureAwait(false);
        if (profil?.Id is null)
        {
            return Resultat<IdentiteExterne>.Echec(EchangeEchoue);
        }

        // E-mail primaire VÉRIFIÉ uniquement (jamais supposé public) :
        using var reponseEmails = await api.GetAsync("user/emails", ct).ConfigureAwait(false);
        if (!reponseEmails.IsSuccessStatusCode)
        {
            return Resultat<IdentiteExterne>.Echec(EmailNonVerifie);
        }

        var emails = await reponseEmails.Content
            .ReadFromJsonAsync<List<GitHubEmailResponse>>(JsonOptions, ct)
            .ConfigureAwait(false);
        var email = emails?.FirstOrDefault(item => item.Primary && item.Verified)?.Email;
        if (string.IsNullOrWhiteSpace(email))
        {
            return Resultat<IdentiteExterne>.Echec(EmailNonVerifie);
        }

        return Resultat<IdentiteExterne>.Succes(
            new IdentiteExterne("github", profil.Id.Value.ToString(CultureInfo.InvariantCulture), email, true, profil.Name, null));
    }

    // ---- Divers ----

    private string RedirectUri() =>
        optionsAccessor.Value.RetourBaseUrl.TrimEnd('/') + "/auth/external-callback";

    private static string Aleatoire(int octets) =>
        Base64Url(RandomNumberGenerator.GetBytes(octets));

    private static string Base64Url(byte[] octets) =>
        Convert.ToBase64String(octets).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private sealed record GoogleTokenResponse([property: JsonPropertyName("id_token")] string? IdToken);

    private sealed record GitHubTokenResponse([property: JsonPropertyName("access_token")] string? AccessToken);

    private sealed record GitHubProfilResponse(
        [property: JsonPropertyName("id")] long? Id,
        [property: JsonPropertyName("login")] string? Login,
        [property: JsonPropertyName("name")] string? Name);

    private sealed record GitHubEmailResponse(
        [property: JsonPropertyName("email")] string? Email,
        [property: JsonPropertyName("primary")] bool Primary,
        [property: JsonPropertyName("verified")] bool Verified);
}
