namespace MediaLib.Shared.Dto;

using System.ComponentModel.DataAnnotations;

/// <summary>Création/modification d'un workflow (graphe JSON validé à l'entrée).</summary>
public sealed record WorkflowDefinitionRequest
{
    [Required(ErrorMessage = "La clé est requise.")]
    [StringLength(64, MinimumLength = 2, ErrorMessage = "La clé doit contenir entre 2 et 64 caractères.")]
    [RegularExpression("^[a-z0-9-]+$", ErrorMessage = "La clé ne doit contenir que minuscules, chiffres et tirets.")]
    public string Cle { get; init; } = string.Empty;

    [Required(ErrorMessage = "Le nom est requis.")]
    [StringLength(120, MinimumLength = 2, ErrorMessage = "Le nom doit contenir entre 2 et 120 caractères.")]
    public string Nom { get; init; } = string.Empty;

    [StringLength(500, ErrorMessage = "La description ne peut pas dépasser 500 caractères.")]
    public string? Description { get; init; }

    [Required(ErrorMessage = "Le déclencheur est requis.")]
    [StringLength(100, ErrorMessage = "Le déclencheur ne peut pas dépasser 100 caractères.")]
    public string Declencheur { get; init; } = string.Empty;

    [Required(ErrorMessage = "Le graphe JSON est requis.")]
    public string GrapheJson { get; init; } = string.Empty;
}

/// <summary>Déclenchement manuel d'un workflow.</summary>
public sealed record WorkflowExecutionRequest
{
    [Required(ErrorMessage = "Le payload JSON est requis.")]
    public string PayloadJson { get; init; } = "{}";
}

/// <summary>Décision d'approbation d'une étape.</summary>
public sealed record WorkflowDecisionRequest
{
    [Required(ErrorMessage = "La décision est requise.")]
    public bool Approuvee { get; init; }

    [StringLength(500, ErrorMessage = "Le commentaire ne peut pas dépasser 500 caractères.")]
    public string? Commentaire { get; init; }
}
