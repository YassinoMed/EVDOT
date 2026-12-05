namespace MediaLib.Shared.Dto;

using System.ComponentModel.DataAnnotations;

/// <summary>Création d'un exemplaire physique.</summary>
public sealed record ExemplaireCreer
{
    [Required(ErrorMessage = "Le code-barres est requis.")]
    [StringLength(64, ErrorMessage = "Le code-barres ne peut pas dépasser 64 caractères.")]
    public string CodeBarres { get; init; } = string.Empty;

    [StringLength(200, ErrorMessage = "L'emplacement ne peut pas dépasser 200 caractères.")]
    public string? Emplacement { get; init; }
}

/// <summary>Modification de l'emplacement ou de l'état d'un exemplaire.</summary>
public sealed record ExemplaireModifier
{
    [StringLength(200, ErrorMessage = "L'emplacement ne peut pas dépasser 200 caractères.")]
    public string? Emplacement { get; init; }

    [RegularExpression(
        "^(Disponible|Emprunte|Reserve|Perdu|Retire)$",
        ErrorMessage = "L'état de l'exemplaire est invalide.")]
    public string? Etat { get; init; }
}

/// <summary>Exemplaire physique exposé au personnel.</summary>
public sealed record ExemplaireDto(
    int Id,
    int LivreId,
    string CodeBarres,
    string Etat,
    string? Emplacement,
    DateTimeOffset DateAcquisition);
