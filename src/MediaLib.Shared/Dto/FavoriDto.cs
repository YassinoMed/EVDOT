namespace MediaLib.Shared.Dto;

/// <summary>Livre favori d'un membre.</summary>
public sealed record FavoriDto(
    int LivreId,
    string Titre,
    string AuteurNomComplet,
    string CategorieLibelle,
    string? CouvertureUrl,
    int NombreDisponibles,
    DateTimeOffset DateAjout);
