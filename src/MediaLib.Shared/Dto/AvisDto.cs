namespace MediaLib.Shared.Dto;

using System.ComponentModel.DataAnnotations;

/// <summary>Dépôt d'un avis sur un livre emprunté.</summary>
public sealed record AvisCreer
{
    [Range(1, 5, ErrorMessage = "La note doit être comprise entre 1 et 5.")]
    public int Note { get; init; }

    [StringLength(1000, ErrorMessage = "Le commentaire ne peut pas dépasser 1000 caractères.")]
    public string? Commentaire { get; init; }
}

/// <summary>Avis exposé au public ou à la modération.</summary>
public sealed record AvisDto(
    int Id,
    int LivreId,
    string LivreTitre,
    string UtilisateurId,
    string UtilisateurNomComplet,
    int Note,
    string? Commentaire,
    string Statut,
    DateTimeOffset DateCreation,
    DateTimeOffset? DateModeration);
