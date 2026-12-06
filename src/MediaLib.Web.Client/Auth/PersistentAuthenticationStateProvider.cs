using System.Security.Claims;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

namespace MediaLib.Web.Client.Auth;

/// <summary>
/// Restaure l'état d'authentification sérialisé par l'hôte Blazor Server.
/// Seules les données de rôle et d'identité sont transportées : aucun jeton d'API
/// ni identifiant de session BFF n'est exposé au WebAssembly.
/// </summary>
public sealed class PersistentAuthenticationStateProvider : AuthenticationStateProvider
{
    private const string PersistenceKey = "__internal__AuthenticationState";

    private readonly Task<AuthenticationState> _authenticationStateTask;

    public PersistentAuthenticationStateProvider(PersistentComponentState persistentComponentState)
    {
        ArgumentNullException.ThrowIfNull(persistentComponentState);

        if (persistentComponentState.TryTakeFromJson<AuthenticationStateData?>(
                PersistenceKey,
                out var authenticationStateData)
            && authenticationStateData is not null)
        {
            var claims = authenticationStateData.Claims?
                .Select(claim => new Claim(claim.Type, claim.Value))
                .ToArray() ?? [];

            var identity = new ClaimsIdentity(
                claims,
                "BffSession",
                authenticationStateData.NameClaimType ?? ClaimsIdentity.DefaultNameClaimType,
                authenticationStateData.RoleClaimType ?? ClaimsIdentity.DefaultRoleClaimType);

            _authenticationStateTask = Task.FromResult(
                new AuthenticationState(new ClaimsPrincipal(identity)));
        }
        else
        {
            _authenticationStateTask = Task.FromResult(
                new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity())));
        }
    }

    public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
        _authenticationStateTask;
}
