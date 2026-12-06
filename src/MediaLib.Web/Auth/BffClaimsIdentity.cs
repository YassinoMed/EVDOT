using System.Security.Claims;
using MediaLib.Shared.Dto;

namespace MediaLib.Web.Auth;

/// <summary>
/// Identité de session BFF. SessionId reste une propriété serveur et n'est pas sérialisée
/// dans l'état Blazor envoyé au navigateur.
/// </summary>
public sealed class BffClaimsIdentity : ClaimsIdentity
{
    public BffClaimsIdentity(string sessionId, ProfilDto profil, string authenticationType)
        : base(BuildClaims(profil), authenticationType, ClaimTypes.Name, ClaimTypes.Role)
    {
        SessionId = sessionId;
    }

    public string SessionId { get; }

    private static List<Claim> BuildClaims(ProfilDto profil)
    {
        var nomComplet = string.Join(' ', new[] { profil.Prenom, profil.Nom }
            .Where(part => !string.IsNullOrWhiteSpace(part)));

        return
        [
            new Claim(ClaimTypes.NameIdentifier, profil.Id),
            new Claim(ClaimTypes.Name, nomComplet),
            new Claim(ClaimTypes.Email, profil.Email),
            new Claim(ClaimTypes.Role, profil.Role),
        ];
    }
}
