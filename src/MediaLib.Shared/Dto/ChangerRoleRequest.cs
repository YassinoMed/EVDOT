namespace MediaLib.Shared.Dto;

using System.ComponentModel.DataAnnotations;
using MediaLib.Shared.Constants;

/// <summary>Rôle unique attribué à un utilisateur.</summary>
public sealed record ChangerRoleRequest
{
    [Required(ErrorMessage = "Le rôle est requis.")]
    [RegularExpression("^(Membre|Bibliothecaire|Admin)$", ErrorMessage = "Le rôle est invalide.")]
    public string Role { get; init; } = Roles.Membre;
}
