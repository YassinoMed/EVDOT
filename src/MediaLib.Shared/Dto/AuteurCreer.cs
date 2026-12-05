namespace MediaLib.Shared.Dto;

using System.ComponentModel.DataAnnotations;

/// <summary>
/// Données de création d'un auteur.
/// </summary>
public record AuteurCreer
{
    [Required(ErrorMessage = "Le nom est requis.")]
    [StringLength(100)]
    public string Nom { get; init; } = string.Empty;

    [Required(ErrorMessage = "Le prénom est requis.")]
    [StringLength(100)]
    public string Prenom { get; init; } = string.Empty;

    [StringLength(2000)]
    public string? Biographie { get; init; }
}
