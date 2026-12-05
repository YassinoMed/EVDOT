namespace MediaLib.Shared.Dto;

/// <summary>Réponse d'authentification contenant les jetons.</summary>
public sealed record TokenResponse(
    string AccessToken,
    DateTimeOffset AccessTokenExpiration,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiration);
