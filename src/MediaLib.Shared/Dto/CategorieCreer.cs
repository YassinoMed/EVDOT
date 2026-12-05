namespace MediaLib.Shared.Dto;

using System.ComponentModel.DataAnnotations;

/// <summary>
/// Données de création d'une catégorie.
/// </summary>
public record CategorieCreer
{
    [Required(ErrorMessage = "Le libellé est requis.")]
    [StringLength(100)]
    public string Libelle { get; init; } = string.Empty;
}
