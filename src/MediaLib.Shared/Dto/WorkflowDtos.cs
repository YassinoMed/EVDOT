namespace MediaLib.Shared.Dto;

using System.ComponentModel.DataAnnotations;

/// <summary>Définition de workflow exposée à l'administration (graphe JSON inclus pour l'édition).</summary>
public sealed record WorkflowDefinitionDto(
    Guid Id,
    string Cle,
    string Nom,
    string? Description,
    int Version,
    string Statut,
    string Declencheur,
    string GrapheJson,
    DateTimeOffset DateCreation,
    DateTimeOffset DateMiseAJour);

public sealed record WorkflowCreationRequest
{
    [Required(ErrorMessage = "La clé est requise.")]
    [StringLength(64, MinimumLength = 2, ErrorMessage = "La clé doit contenir entre 2 et 64 caractères.")]
    public string Cle { get; init; } = string.Empty;

    [Required(ErrorMessage = "Le nom est requis.")]
    [StringLength(120, ErrorMessage = "Le nom ne peut pas dépasser 120 caractères.")]
    public string Nom { get; init; } = string.Empty;

    [StringLength(1000, ErrorMessage = "La description ne peut pas dépasser 1000 caractères.")]
    public string? Description { get; init; }

    [Required(ErrorMessage = "Le déclencheur est requis.")]
    [StringLength(100, ErrorMessage = "Le déclencheur ne peut pas dépasser 100 caractères.")]
    public string Declencheur { get; init; } = string.Empty;

    [Required(ErrorMessage = "Le graphe JSON est requis.")]
    public string GrapheJson { get; init; } = string.Empty;
}

public sealed record WorkflowModificationRequest
{
    [Required(ErrorMessage = "Le nom est requis.")]
    [StringLength(120, ErrorMessage = "Le nom ne peut pas dépasser 120 caractères.")]
    public string Nom { get; init; } = string.Empty;

    [StringLength(1000, ErrorMessage = "La description ne peut pas dépasser 1000 caractères.")]
    public string? Description { get; init; }

    [Required(ErrorMessage = "Le déclencheur est requis.")]
    [StringLength(100, ErrorMessage = "Le déclencheur ne peut pas dépasser 100 caractères.")]
    public string Declencheur { get; init; } = string.Empty;

    [Required(ErrorMessage = "Le graphe JSON est requis.")]
    public string GrapheJson { get; init; } = string.Empty;
}
