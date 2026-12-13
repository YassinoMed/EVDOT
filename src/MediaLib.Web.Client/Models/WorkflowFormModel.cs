using System.ComponentModel.DataAnnotations;

using MediaLib.Shared.Dto;

namespace MediaLib.Web.Client.Models;

public sealed class WorkflowFormModel
{
    [Required(ErrorMessage = "La clé est requise.")]
    [StringLength(64, MinimumLength = 2, ErrorMessage = "La clé doit contenir entre 2 et 64 caractères.")]
    public string Cle { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le nom est requis.")]
    [StringLength(120, ErrorMessage = "Le nom ne peut pas dépasser 120 caractères.")]
    public string Nom { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "La description ne peut pas dépasser 1000 caractères.")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Le déclencheur est requis.")]
    [StringLength(100, ErrorMessage = "Le déclencheur ne peut pas dépasser 100 caractères.")]
    public string Declencheur { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le graphe JSON est requis.")]
    public string GrapheJson { get; set; } = string.Empty;

    public WorkflowCreationRequest ToRequest() => new()
    {
        Cle = Cle.Trim(),
        Nom = Nom.Trim(),
        Description = string.IsNullOrWhiteSpace(Description) ? null : Description.Trim(),
        Declencheur = Declencheur.Trim(),
        GrapheJson = GrapheJson.Trim(),
    };
}
