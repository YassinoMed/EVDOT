namespace MediaLib.Application.Ports;

using MediaLib.Domain.Entities;

/// <summary>
/// Génération et validation des jetons d'accès (JWT).
/// </summary>
public interface ITokenService
{
    /// <summary>
    /// Génère un jeton d'accès signé et sa date d'expiration.
    /// </summary>
    (string Token, DateTimeOffset ExpiresAt) GenererAccessToken(Utilisateur utilisateur, IReadOnlyList<string> roles);
}
