namespace MediaLib.Shared.Dto;

using System.ComponentModel.DataAnnotations;

/// <summary>Données de connexion.</summary>
public sealed record ConnexionRequest
{
    [Required(ErrorMessage = "L'e-mail est requis.")]
    [EmailAddress(ErrorMessage = "L'adresse e-mail n'est pas valide.")]
    public string Email { get; init; } = string.Empty;

    [Required(ErrorMessage = "Le mot de passe est requis.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Le mot de passe est invalide.")]
    public string MotDePasse { get; init; } = string.Empty;

    [RegularExpression("^[0-9]{6}$", ErrorMessage = "Le code doit contenir 6 chiffres.")]
    public string? CodeTotp { get; init; }
}
