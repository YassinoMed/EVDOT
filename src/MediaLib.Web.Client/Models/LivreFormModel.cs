using System.ComponentModel.DataAnnotations;

namespace MediaLib.Web.Client.Models;

public sealed class LivreFormModel
{
    [Required(ErrorMessage = "Le titre est requis.")]
    [StringLength(200, MinimumLength = 2, ErrorMessage = "Le titre doit contenir entre 2 et 200 caractères.")]
    public string Titre { get; set; } = string.Empty;

    [Required(ErrorMessage = "L'ISBN est requis.")]
    [StringLength(13, MinimumLength = 10, ErrorMessage = "L'ISBN doit contenir 10 ou 13 caractères.")]
    public string Isbn { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Le résumé ne peut pas dépasser 1000 caractères.")]
    public string? Resume { get; set; }

    [Range(1000, 2100, ErrorMessage = "L'année doit être comprise entre 1000 et 2100.")]
    public int? AnneePublication { get; set; }

    [Range(1, 1000, ErrorMessage = "Le nombre d'exemplaires doit être compris entre 1 et 1000.")]
    public int NombreExemplaires { get; set; } = 1;

    [StringLength(500, ErrorMessage = "L'URL de couverture ne peut pas dépasser 500 caractères.")]
    public string? CouvertureUrl { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "L'auteur est requis.")]
    public int AuteurId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "La catégorie est requise.")]
    public int CategorieId { get; set; }

    public static LivreFormModel FromDetail(LivreDetail livre) => new()
    {
        Titre = livre.Titre,
        Isbn = livre.Isbn,
        Resume = livre.Resume,
        AnneePublication = livre.AnneePublication,
        NombreExemplaires = livre.NombreExemplaires,
        CouvertureUrl = livre.CouvertureUrl,
        AuteurId = livre.AuteurId,
        CategorieId = livre.CategorieId,
    };

    public LivreCreer ToCreate() => new()
    {
        Titre = Titre.Trim(),
        Isbn = Isbn.Trim(),
        Resume = string.IsNullOrWhiteSpace(Resume) ? null : Resume.Trim(),
        AnneePublication = AnneePublication,
        NombreExemplaires = NombreExemplaires,
        CouvertureUrl = string.IsNullOrWhiteSpace(CouvertureUrl) ? null : CouvertureUrl.Trim(),
        AuteurId = AuteurId,
        CategorieId = CategorieId,
    };

    public LivreModifier ToModify() => new()
    {
        Titre = Titre.Trim(),
        Isbn = Isbn.Trim(),
        Resume = string.IsNullOrWhiteSpace(Resume) ? null : Resume.Trim(),
        AnneePublication = AnneePublication,
        NombreExemplaires = NombreExemplaires,
        CouvertureUrl = string.IsNullOrWhiteSpace(CouvertureUrl) ? null : CouvertureUrl.Trim(),
        AuteurId = AuteurId,
        CategorieId = CategorieId,
    };
}
