using System.ComponentModel.DataAnnotations;

namespace MediaLib.Web.Client.Models;

public sealed class AuteurFormModel
{
    [Required(ErrorMessage = "Le nom est requis.")]
    [StringLength(100, ErrorMessage = "Le nom ne peut pas dépasser 100 caractères.")]
    public string Nom { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le prénom est requis.")]
    [StringLength(100, ErrorMessage = "Le prénom ne peut pas dépasser 100 caractères.")]
    public string Prenom { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "La biographie ne peut pas dépasser 2000 caractères.")]
    public string? Biographie { get; set; }

    public static AuteurFormModel FromDto(AuteurDto auteur) => new()
    {
        Nom = auteur.Nom,
        Prenom = auteur.Prenom,
        Biographie = auteur.Biographie,
    };

    public AuteurCreer ToRequest() => new()
    {
        Nom = Nom.Trim(),
        Prenom = Prenom.Trim(),
        Biographie = string.IsNullOrWhiteSpace(Biographie) ? null : Biographie.Trim(),
    };
}
