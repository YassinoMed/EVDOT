namespace MediaLib.Shared.Dto;

using System.ComponentModel.DataAnnotations;

/// <summary>Secret TOTP et URI à scanner pour activer la double authentification.</summary>
public sealed record DeuxFacteursSetupDto(string Secret, string UriOtpauth);

/// <summary>Validation du premier code TOTP.</summary>
public sealed record DeuxFacteursActiverRequest
{
    [Required(ErrorMessage = "Le code est requis.")]
    [RegularExpression("^[0-9]{6}$", ErrorMessage = "Le code doit contenir 6 chiffres.")]
    public string Code { get; init; } = string.Empty;
}

/// <summary>Désactivation de la double authentification.</summary>
public sealed record DeuxFacteursDesactiverRequest
{
    [Required(ErrorMessage = "Le mot de passe est requis.")]
    public string MotDePasse { get; init; } = string.Empty;

    [Required(ErrorMessage = "Le code est requis.")]
    [RegularExpression("^[0-9]{6}$", ErrorMessage = "Le code doit contenir 6 chiffres.")]
    public string Code { get; init; } = string.Empty;
}

/// <summary>Changement de mot de passe.</summary>
public sealed record MotDePasseChangerRequest
{
    [Required(ErrorMessage = "Le mot de passe actuel est requis.")]
    public string MotDePasseActuel { get; init; } = string.Empty;

    [Required(ErrorMessage = "Le nouveau mot de passe est requis.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Le mot de passe doit contenir au moins 8 caractères.")]
    [RegularExpression(
        @"^(?=.*[A-Z])(?=.*[0-9]).+$",
        ErrorMessage = "Le mot de passe doit contenir au moins une majuscule et un chiffre.")]
    public string NouveauMotDePasse { get; init; } = string.Empty;
}

/// <summary>État de la double authentification du compte.</summary>
public sealed record DeuxFacteursEtatDto(bool Actif);

/// <summary>Sauvegarde disponible sur le serveur.</summary>
public sealed record SauvegardeDto(string NomFichier, long TailleOctets, DateTimeOffset DateCreation);
