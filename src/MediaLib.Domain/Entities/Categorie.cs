namespace MediaLib.Domain.Entities;

/// <summary>
/// Catégorie de livres.
/// </summary>
public sealed class Categorie
{
    private Categorie()
    {
    }

    public Categorie(int id, string libelle)
    {
        if (string.IsNullOrWhiteSpace(libelle))
        {
            throw new ArgumentException("Le libellé est requis.", nameof(libelle));
        }

        Id = id;
        Libelle = libelle;
    }

    public int Id { get; private set; }
    public string Libelle { get; private set; } = string.Empty;

    public void MettreAjour(string libelle)
    {
        if (string.IsNullOrWhiteSpace(libelle))
        {
            throw new ArgumentException("Le libellé est requis.", nameof(libelle));
        }

        Libelle = libelle;
    }
}
