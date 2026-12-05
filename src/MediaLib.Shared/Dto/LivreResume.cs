namespace MediaLib.Shared.Dto;

/// <summary>Projection paginée d'un livre pour le catalogue public.</summary>
public sealed record LivreResume(
    int Id,
    string Titre,
    string Isbn,
    string AuteurNomComplet,
    string CategorieLibelle,
    int? AnneePublication,
    int NombreDisponibles,
    int NombreExemplaires,
    string? CouvertureUrl,
    double? NoteMoyenne = null);
