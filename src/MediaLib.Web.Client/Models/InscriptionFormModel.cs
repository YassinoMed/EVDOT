using System.ComponentModel.DataAnnotations;

namespace MediaLib.Web.Client.Models;

public sealed class InscriptionFormModel
{
    [Required(ErrorMessage = "L'e-mail est requis.")]
    [EmailAddress(ErrorMessage = "L'adresse e-mail n'est pas valide.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le mot de passe est requis.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Le mot de passe doit contenir au moins 8 caractères.")]
    [RegularExpression(
        @"^(?=.*[A-Z])(?=.*[0-9]).+$",
        ErrorMessage = "Le mot de passe doit contenir au moins une majuscule et un chiffre.")]
    public string MotDePasse { get; set; } = string.Empty;

    [StringLength(100, ErrorMessage = "Le nom ne peut pas dépasser 100 caractères.")]
    public string? Nom { get; set; }

    [StringLength(100, ErrorMessage = "Le prénom ne peut pas dépasser 100 caractères.")]
    public string? Prenom { get; set; }

    public InscriptionRequest ToRequest() => new()
    {
        Email = Email.Trim(),
        MotDePasse = MotDePasse,
        Nom = string.IsNullOrWhiteSpace(Nom) ? null : Nom.Trim(),
        Prenom = string.IsNullOrWhiteSpace(Prenom) ? null : Prenom.Trim(),
    };
}
