using MediaLib.Web.Bff;
using Microsoft.AspNetCore.Components.Authorization;

namespace MediaLib.Web.Auth;

/// <summary>
/// Revalide périodiquement la session BFF côté serveur. L'état transmis au WASM
/// ne contient que les claims utiles à l'interface ; les jetons restent dans le cache BFF.
/// </summary>
public sealed class RevalidatingServerAuthenticationStateProvider(
    ILoggerFactory loggerFactory,
    BffSessionService sessions)
    : Microsoft.AspNetCore.Components.Server.RevalidatingServerAuthenticationStateProvider(loggerFactory)
{
    protected override TimeSpan RevalidationInterval => TimeSpan.FromMinutes(1);

    protected override async Task<bool> ValidateAuthenticationStateAsync(
        AuthenticationState authenticationState,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(authenticationState);

        if (authenticationState.User.Identity?.IsAuthenticated != true
            || authenticationState.User.Identity is not BffClaimsIdentity identity)
        {
            return false;
        }

        var session = await sessions.GetAsync(identity.SessionId, cancellationToken);
        return session is not null && session.Profile.Actif;
    }
}
