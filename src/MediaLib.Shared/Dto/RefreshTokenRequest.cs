namespace MediaLib.Shared.Dto;

using System.ComponentModel.DataAnnotations;

/// <summary>Jeton opaque présenté pour rotation.</summary>
public sealed record RefreshTokenRequest
{
    [Required(ErrorMessage = "Le jeton de rafraîchissement est requis.")]
    public string RefreshToken { get; init; } = string.Empty;
}
