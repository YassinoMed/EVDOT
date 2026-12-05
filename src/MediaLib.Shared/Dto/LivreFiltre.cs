namespace MediaLib.Shared.Dto;

using System.ComponentModel.DataAnnotations;

/// <summary>Filtres et pagination du catalogue public.</summary>
public sealed record LivreFiltre(
    string? Titre = null,
    string? Auteur = null,
    int? CategorieId = null,
    [Range(1, int.MaxValue, ErrorMessage = "La page doit être supérieure ou égale à 1.")] int Page = 1,
    [Range(1, 100, ErrorMessage = "La taille doit être comprise entre 1 et 100.")] int Taille = 20,
    string? Tri = "titre",
    string? Sens = "asc");
