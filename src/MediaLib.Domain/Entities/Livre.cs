namespace MediaLib.Domain.Entities;

using MediaLib.Domain;
using MediaLib.Domain.ValueObjects;

/// <summary>
/// Agrégat Livre. Porte les invariants de disponibilité (R2, R6) et le jeton de concurrence (RowVersion).
/// </summary>
public sealed class Livre
{
    private Livre()
    {
    }

    public Livre(
        int id,
        string titre,
        Isbn isbn,
        string? resume,
        int? anneePublication,
        int nombreExemplaires,
        int nombreDisponibles,
        string? couvertureUrl,
        int auteurId,
        int categorieId)
    {
        ArgumentNullException.ThrowIfNull(isbn);

        if (string.IsNullOrWhiteSpace(titre))
        {
            throw new ArgumentException("Le titre est requis.", nameof(titre));
        }

        if (nombreExemplaires < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(nombreExemplaires), "Le nombre d'exemplaires doit être >= 1.");
        }

        if (nombreDisponibles < 0 || nombreDisponibles > nombreExemplaires)
        {
            throw new ArgumentOutOfRangeException(
                nameof(nombreDisponibles),
                "Le nombre d'exemplaires disponibles doit être compris entre 0 et le nombre total.");
        }

        Id = id;
        Titre = titre.Trim();
        Isbn = isbn;
        Resume = resume;
        AnneePublication = anneePublication;
        NombreExemplaires = nombreExemplaires;
        NombreDisponibles = nombreDisponibles;
        CouvertureUrl = couvertureUrl;
        AuteurId = auteurId;
        CategorieId = categorieId;
    }

    public int Id { get; private set; }
    public string Titre { get; private set; } = string.Empty;
    public Isbn Isbn { get; private set; } = null!;
    public string? Resume { get; private set; }
    public int? AnneePublication { get; private set; }
    public int NombreExemplaires { get; private set; }
    public int NombreDisponibles { get; private set; }
    public string? CouvertureUrl { get; private set; }
    public int AuteurId { get; private set; }
    public int CategorieId { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    /// <summary>R2 : un emprunt est refusé si aucun exemplaire n'est disponible.</summary>
    public Resultat Emprunter()
    {
        if (NombreDisponibles <= 0)
        {
            return ErreursMetier.PlusDExemplairesDisponibles;
        }

        NombreDisponibles--;
        return Resultat.Succes();
    }

    /// <summary>R6 : un retour ré-incrémente le stock sans dépasser le nombre total.</summary>
    public Resultat RetournerExemplaire()
    {
        if (NombreDisponibles >= NombreExemplaires)
        {
            return ErreursMetier.StockIncoherent;
        }

        NombreDisponibles++;
        return Resultat.Succes();
    }

    /// <summary>Définit ou retire l'URL de couverture.</summary>
    public void DefinirCouverture(string? couvertureUrl)
    {
        CouvertureUrl = string.IsNullOrWhiteSpace(couvertureUrl) ? null : couvertureUrl.Trim();
    }

    /// <summary>Ajoute un exemplaire physique au stock agrégé.</summary>
    public void AjouterExemplaire()
    {
        NombreExemplaires++;
        NombreDisponibles++;
    }

    /// <summary>Retire un exemplaire physique du stock agrégé.</summary>
    public Resultat RetirerExemplaire()
    {
        if (NombreExemplaires <= 1)
        {
            return ErreursMetier.ExemplairesInvalide;
        }

        if (NombreDisponibles <= 0)
        {
            return ErreursMetier.StockIncoherent;
        }

        NombreExemplaires--;
        NombreDisponibles--;
        return Resultat.Succes();
    }

    /// <summary>Retire un exemplaire déjà sorti (perdu/volé) : seul le total diminue.</summary>
    public Resultat RetirerExemplaireEmprunte()
    {
        if (NombreExemplaires <= 1)
        {
            return ErreursMetier.ExemplairesInvalide;
        }

        if (NombreDisponibles >= NombreExemplaires)
        {
            return ErreursMetier.StockIncoherent;
        }

        NombreExemplaires--;
        return Resultat.Succes();
    }

    /// <summary>Remplacement complet d'un livre, sans modifier le stock disponible.</summary>
    public Resultat MettreAjour(
        string titre,
        Isbn isbn,
        string? resume,
        int? anneePublication,
        int nombreExemplaires,
        int nombreDisponibles,
        string? couvertureUrl,
        int auteurId,
        int categorieId)
    {
        ArgumentNullException.ThrowIfNull(isbn);

        if (string.IsNullOrWhiteSpace(titre))
        {
            return ErreursMetier.ChampRequis("titre");
        }

        if (nombreExemplaires < 1)
        {
            return ErreursMetier.ExemplairesInvalide;
        }

        if (nombreDisponibles < 0 || nombreDisponibles > nombreExemplaires)
        {
            return ErreursMetier.StockIncoherent;
        }

        Titre = titre.Trim();
        Isbn = isbn;
        Resume = resume;
        AnneePublication = anneePublication;
        NombreExemplaires = nombreExemplaires;
        NombreDisponibles = nombreDisponibles;
        CouvertureUrl = couvertureUrl;
        AuteurId = auteurId;
        CategorieId = categorieId;
        return Resultat.Succes();
    }
}
