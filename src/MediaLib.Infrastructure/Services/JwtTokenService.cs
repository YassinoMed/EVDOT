namespace MediaLib.Infrastructure.Services;

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using MediaLib.Application.Ports;
using MediaLib.Domain.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

public sealed class JwtTokenService : ITokenService
{
    private readonly JwtSettings _settings;
    private readonly IClock _clock;

    public JwtTokenService(IConfiguration configuration, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        _clock = clock;
        _settings = new JwtSettings(
            configuration["Jwt:Key"]
                ?? throw new InvalidOperationException("Jwt:Key est requise (User Secrets ou variable d'environnement)."),
            configuration["Jwt:Issuer"] ?? "MediaLib",
            configuration["Jwt:Audience"] ?? "MediaLib",
            configuration.GetValue<int?>("Jwt:AccessTokenLifetimeMinutes") ?? 15);
    }

    public (string Token, DateTimeOffset ExpiresAt) GenererAccessToken(
        Utilisateur utilisateur,
        IReadOnlyList<string> roles)
    {
        ArgumentNullException.ThrowIfNull(utilisateur);
        ArgumentNullException.ThrowIfNull(roles);

        var maintenant = _clock.UtcNow;
        var expiration = maintenant.AddMinutes(_settings.AccessTokenLifetimeMinutes);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, utilisateur.Id),
            new(JwtRegisteredClaimNames.Email, utilisateur.Email),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new(ClaimTypes.NameIdentifier, utilisateur.Id),
        };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.Key));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            claims: claims,
            notBefore: maintenant.UtcDateTime,
            expires: expiration.UtcDateTime,
            signingCredentials: credentials);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiration);
    }

    private sealed record JwtSettings(
        string Key,
        string Issuer,
        string Audience,
        int AccessTokenLifetimeMinutes);
}
