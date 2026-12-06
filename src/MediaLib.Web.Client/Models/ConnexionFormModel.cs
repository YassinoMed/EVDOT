using System.ComponentModel.DataAnnotations;

namespace MediaLib.Web.Client.Models;

public sealed class ConnexionFormModel
{
    [Required(ErrorMessage = "L'e-mail est requis.")]
    [EmailAddress(ErrorMessage = "L'adresse e-mail n'est pas valide.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le mot de passe est requis.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Le mot de passe est invalide.")]
    public string MotDePasse { get; set; } = string.Empty;

    public ConnexionRequest ToRequest() => new()
    {
        Email = Email.Trim(),
        MotDePasse = MotDePasse,
    };
}
