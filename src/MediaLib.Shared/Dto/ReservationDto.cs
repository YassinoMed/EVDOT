namespace MediaLib.Shared.Dto;

using System.ComponentModel.DataAnnotations;

/// <summary>Demande de réservation d'un livre.</summary>
public sealed record ReservationCreer
{
    [Range(1, int.MaxValue, ErrorMessage = "L'identifiant du livre est invalide.")]
    public int LivreId { get; init; }
}

/// <summary>Réservation exposée à son propriétaire.</summary>
public sealed record ReservationDto(
    int Id,
    int LivreId,
    string LivreTitre,
    string LivreAuteur,
    string? CouvertureUrl,
    DateTimeOffset DateCreation,
    string Statut,
    int? Rang,
    DateTimeOffset? DateExpiration);

/// <summary>Réservation exposée au personnel avec l'identité du membre.</summary>
public sealed record ReservationAdminDto(
    int Id,
    int LivreId,
    string LivreTitre,
    string UtilisateurId,
    string UtilisateurEmail,
    string UtilisateurNomComplet,
    DateTimeOffset DateCreation,
    string Statut,
    DateTimeOffset? DateExpiration);
