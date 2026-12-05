namespace MediaLib.Shared.Dto;

/// <summary>Représentation complète d'un livre.</summary>
public sealed record LivreDetail(
    int Id,
    string Titre,
    string Isbn,
    string? Resume,
    int? AnneePublication,
    int NombreExemplaires,
    int NombreDisponibles,
    string? CouvertureUrl,
    int AuteurId,
    string AuteurNomComplet,
    int CategorieId,
    string CategorieLibelle,
    double? NoteMoyenne = null,
    int NombreAvis = 0);
