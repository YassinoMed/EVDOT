using System.ComponentModel.DataAnnotations;

namespace MediaLib.Web.Client.Models;

public sealed class CategorieFormModel
{
    [Required(ErrorMessage = "Le libellé est requis.")]
    [StringLength(100, ErrorMessage = "Le libellé ne peut pas dépasser 100 caractères.")]
    public string Libelle { get; set; } = string.Empty;

    public static CategorieFormModel FromDto(CategorieDto categorie) => new()
    {
        Libelle = categorie.Libelle,
    };

    public CategorieCreer ToRequest() => new()
    {
        Libelle = Libelle.Trim(),
    };
}
