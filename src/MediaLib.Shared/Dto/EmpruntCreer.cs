namespace MediaLib.Shared.Dto;

using System.ComponentModel.DataAnnotations;

/// <summary>
/// Données nécessaires pour créer un emprunt.
/// </summary>
public record EmpruntCreer
{
    [Required(ErrorMessage = "Le livre est requis.")]
    [Range(1, int.MaxValue, ErrorMessage = "L'identifiant du livre est invalide.")]
    public int LivreId { get; init; }
}
