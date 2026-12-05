namespace MediaLib.Domain.Entities;

/// <summary>Catégories de notifications affichées au membre.</summary>
public enum TypeNotification
{
    Systeme = 0,
    ReservationDisponible = 1,
    ReservationExpiree = 2,
    EmpruntARendre = 3,
    EmpruntEnRetard = 4,
    Amende = 5,
    AvisModere = 6,
}

/// <summary>Notification persistée, lue ou non par son destinataire.</summary>
public sealed class Notification
{
    private Notification()
    {
    }

    public Notification(
        int id,
        string utilisateurId,
        TypeNotification type,
        string titre,
        string message,
        string? lien,
        DateTimeOffset dateCreation,
        DateTimeOffset? dateLecture = null)
    {
        if (string.IsNullOrWhiteSpace(utilisateurId))
        {
            throw new ArgumentException("L'identifiant utilisateur est requis.", nameof(utilisateurId));
        }

        if (string.IsNullOrWhiteSpace(titre))
        {
            throw new ArgumentException("Le titre est requis.", nameof(titre));
        }

        if (string.IsNullOrWhiteSpace(message))
        {
            throw new ArgumentException("Le message est requis.", nameof(message));
        }

        Id = id;
        UtilisateurId = utilisateurId;
        Type = type;
        Titre = titre.Trim();
        Message = message.Trim();
        Lien = lien;
        DateCreation = dateCreation;
        DateLecture = dateLecture;
    }

    public int Id { get; private set; }
    public string UtilisateurId { get; private set; } = string.Empty;
    public TypeNotification Type { get; private set; }
    public string Titre { get; private set; } = string.Empty;
    public string Message { get; private set; } = string.Empty;
    public string? Lien { get; private set; }
    public DateTimeOffset DateCreation { get; private set; }
    public DateTimeOffset? DateLecture { get; private set; }

    public bool EstLue => DateLecture is not null;

    public static Notification Creer(
        string utilisateurId,
        TypeNotification type,
        string titre,
        string message,
        string? lien,
        DateTimeOffset dateCreation) =>
        new(0, utilisateurId, type, titre, message, lien, dateCreation);

    public Resultat MarquerLue(DateTimeOffset maintenant)
    {
        if (DateLecture is not null)
        {
            return Resultat.Succes();
        }

        DateLecture = maintenant;
        return Resultat.Succes();
    }
}
