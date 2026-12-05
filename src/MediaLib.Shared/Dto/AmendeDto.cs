namespace MediaLib.Shared.Dto;

/// <summary>Amende exposée au membre ou au personnel.</summary>
public sealed record AmendeDto(
    int Id,
    int EmpruntId,
    string LivreTitre,
    string UtilisateurId,
    string UtilisateurEmail,
    decimal Montant,
    string Motif,
    string Statut,
    DateTimeOffset DateCreation,
    DateTimeOffset? DatePaiement);
