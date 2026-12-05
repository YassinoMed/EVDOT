namespace MediaLib.Domain.Entities;

/// <summary>
/// Auteur d'un ou plusieurs livres.
/// </summary>
public sealed class Auteur
{
    private Auteur()
    {
    }

    public Auteur(int id, string nom, string prenom, string? biographie)
    {
        if (string.IsNullOrWhiteSpace(nom))
        {
            throw new ArgumentException("Le nom est requis.", nameof(nom));
        }

        if (string.IsNullOrWhiteSpace(prenom))
        {
            throw new ArgumentException("Le prénom est requis.", nameof(prenom));
        }

        Id = id;
        Nom = nom;
        Prenom = prenom;
        Biographie = biographie;
    }

    public int Id { get; private set; }
    public string Nom { get; private set; } = string.Empty;
    public string Prenom { get; private set; } = string.Empty;
    public string? Biographie { get; private set; }

    public string NomComplet => $"{Prenom} {Nom}";

    public void MettreAjour(string nom, string prenom, string? biographie)
    {
        if (string.IsNullOrWhiteSpace(nom))
        {
            throw new ArgumentException("Le nom est requis.", nameof(nom));
        }

        if (string.IsNullOrWhiteSpace(prenom))
        {
            throw new ArgumentException("Le prénom est requis.", nameof(prenom));
        }

        Nom = nom;
        Prenom = prenom;
        Biographie = biographie;
    }
}
