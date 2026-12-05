namespace MediaLib.Shared.Dto;

using System.ComponentModel.DataAnnotations;

/// <summary>Données de remplacement complet d'un livre.</summary>
public sealed record LivreModifier
{
    [Required(ErrorMessage = "Le titre est requis.")]
    [StringLength(200, MinimumLength = 2, ErrorMessage = "Le titre doit contenir entre 2 et 200 caractères.")]
    public string Titre { get; init; } = string.Empty;

    [Required(ErrorMessage = "L'ISBN est requis.")]
    [StringLength(13, MinimumLength = 10, ErrorMessage = "L'ISBN doit contenir 10 ou 13 caractères.")]
    public string Isbn { get; init; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Le résumé ne peut pas dépasser 1000 caractères.")]
    public string? Resume { get; init; }

    [Range(1000, 2100, ErrorMessage = "L'année de publication doit être comprise entre 1000 et 2100.")]
    public int? AnneePublication { get; init; }

    [Range(1, 1000, ErrorMessage = "Le nombre d'exemplaires doit être compris entre 1 et 1000.")]
    public int NombreExemplaires { get; init; } = 1;

    [StringLength(500, ErrorMessage = "L'URL de couverture ne peut pas dépasser 500 caractères.")]
    public string? CouvertureUrl { get; init; }

    [Range(1, int.MaxValue, ErrorMessage = "L'identifiant d'auteur est invalide.")]
    public int AuteurId { get; init; }

    [Range(1, int.MaxValue, ErrorMessage = "L'identifiant de catégorie est invalide.")]
    public int CategorieId { get; init; }
}
