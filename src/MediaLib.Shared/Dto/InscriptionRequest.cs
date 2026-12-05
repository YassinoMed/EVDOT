namespace MediaLib.Shared.Dto;

using System.ComponentModel.DataAnnotations;

/// <summary>Données d'inscription d'un nouveau compte.</summary>
public sealed record InscriptionRequest
{
    [Required(ErrorMessage = "L'e-mail est requis.")]
    [EmailAddress(ErrorMessage = "L'adresse e-mail n'est pas valide.")]
    public string Email { get; init; } = string.Empty;

    [Required(ErrorMessage = "Le mot de passe est requis.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Le mot de passe doit contenir au moins 8 caractères.")]
    [RegularExpression(@"^(?=.*[A-Z])(?=.*[0-9]).+$", ErrorMessage = "Le mot de passe doit contenir au moins une majuscule et un chiffre.")]
    public string MotDePasse { get; init; } = string.Empty;

    [StringLength(100)]
    public string? Nom { get; init; }

    [StringLength(100)]
    public string? Prenom { get; init; }
}
