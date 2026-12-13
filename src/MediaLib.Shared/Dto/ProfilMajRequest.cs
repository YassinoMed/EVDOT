namespace MediaLib.Shared.Dto;

using System.ComponentModel.DataAnnotations;

/// <summary>Informations personnelles modifiables par l'utilisateur lui-même.</summary>
public sealed record ProfilMajRequest
{
    [Required(ErrorMessage = "L'e-mail est requis.")]
    [EmailAddress(ErrorMessage = "L'adresse e-mail n'est pas valide.")]
    public string Email { get; init; } = string.Empty;

    [StringLength(100, ErrorMessage = "Le nom ne peut pas dépasser 100 caractères.")]
    public string? Nom { get; init; }

    [StringLength(100, ErrorMessage = "Le prénom ne peut pas dépasser 100 caractères.")]
    public string? Prenom { get; init; }
}
