using System.ComponentModel.DataAnnotations;

using MediaLib.Shared.Dto;

namespace MediaLib.Web.Client.Models;

public sealed class ProfilFormModel
{
    [Required(ErrorMessage = "L'e-mail est requis.")]
    [EmailAddress(ErrorMessage = "L'adresse e-mail n'est pas valide.")]
    public string Email { get; set; } = string.Empty;

    [StringLength(100, ErrorMessage = "Le nom ne peut pas dépasser 100 caractères.")]
    public string? Nom { get; set; }

    [StringLength(100, ErrorMessage = "Le prénom ne peut pas dépasser 100 caractères.")]
    public string? Prenom { get; set; }

    public static ProfilFormModel DepuisProfil(ProfilDto profil) => new()
    {
        Email = profil.Email,
        Nom = profil.Nom,
        Prenom = profil.Prenom,
    };

    public ProfilMajRequest ToRequest() => new()
    {
        Email = Email.Trim(),
        Nom = string.IsNullOrWhiteSpace(Nom) ? null : Nom.Trim(),
        Prenom = string.IsNullOrWhiteSpace(Prenom) ? null : Prenom.Trim(),
    };
}
