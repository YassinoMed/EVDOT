using System.ComponentModel.DataAnnotations;
using MediaLib.Shared.Constants;
using MediaLib.Shared.Dto;

namespace MediaLib.Web.Client.Models;

public sealed class RoleFormModel
{
    [Required(ErrorMessage = "Le rôle est requis.")]
    [RegularExpression(
        "^(Membre|Bibliothecaire|Admin)$",
        ErrorMessage = "Le rôle sélectionné n'est pas valide.")]
    public string Role { get; set; } = Roles.Membre;

    public ChangerRoleRequest ToRequest() => new() { Role = Role };
}
