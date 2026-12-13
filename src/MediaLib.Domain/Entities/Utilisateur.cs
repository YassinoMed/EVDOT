namespace MediaLib.Domain.Entities;

/// <summary>
/// Utilisateur du médiathèque. Modèle de domaine pur (pas de dépendance ASP.NET Identity).
/// </summary>
public sealed class Utilisateur
{
    private Utilisateur()
    {
        Id = string.Empty;
        Email = string.Empty;
        Nom = string.Empty;
        Prenom = string.Empty;
    }

    public Utilisateur(
        string id,
        string email,
        string nom,
        string prenom,
        DateTimeOffset dateInscription,
        bool actif = true,
        DateTimeOffset? lockoutEnd = null)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("L'identifiant est requis.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException("L'e-mail est requis.", nameof(email));
        }

        Id = id;
        Email = email;
        Nom = nom;
        Prenom = prenom;
        DateInscription = dateInscription;
        Actif = actif;
        LockoutEnd = lockoutEnd;
    }

    public string Id { get; private set; }
    public string Email { get; private set; } = string.Empty;
    public string Nom { get; private set; } = string.Empty;
    public string Prenom { get; private set; } = string.Empty;
    public DateTimeOffset DateInscription { get; private set; }
    public bool Actif { get; private set; }
    public DateTimeOffset? LockoutEnd { get; private set; }

    public string NomComplet => string.IsNullOrWhiteSpace(Nom) && string.IsNullOrWhiteSpace(Prenom)
        ? Email
        : $"{Prenom} {Nom}".Trim();

    public bool EstVerrouille(DateTimeOffset maintenant) => LockoutEnd is { } fin && fin > maintenant;

    /// <summary>Modifie les informations personnelles (e-mail, nom, prénom).</summary>
    public void ModifierProfil(string email, string nom, string prenom)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException("L'e-mail est requis.", nameof(email));
        }

        Email = email;
        Nom = nom;
        Prenom = prenom;
    }

    public void Activer()
    {
        Actif = true;
    }

    public void Desactiver()
    {
        Actif = false;
    }
}
