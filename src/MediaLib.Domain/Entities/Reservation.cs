namespace MediaLib.Domain.Entities;

/// <summary>États d'une réservation dans la file d'attente d'un livre.</summary>
public enum StatutReservation
{
    EnAttente = 0,
    Disponible = 1,
    Honoree = 2,
    Annulee = 3,
    Expiree = 4,
}

/// <summary>
/// Réservation d'un livre par un membre. Une réservation active est soit en attente,
/// soit disponible pendant une fenêtre de retrait de trois jours.
/// </summary>
public sealed class Reservation
{
    public const int DureeRetraitJours = 3;
    public const int ReservationsActivesMax = 3;

    private Reservation()
    {
    }

    public Reservation(
        int id,
        int livreId,
        string utilisateurId,
        DateTimeOffset dateCreation,
        StatutReservation statut = StatutReservation.EnAttente,
        DateTimeOffset? dateNotification = null,
        DateTimeOffset? dateExpiration = null,
        DateTimeOffset? dateCloture = null)
    {
        if (string.IsNullOrWhiteSpace(utilisateurId))
        {
            throw new ArgumentException("L'identifiant utilisateur est requis.", nameof(utilisateurId));
        }

        if (livreId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(livreId), "Le livre est requis.");
        }

        Id = id;
        LivreId = livreId;
        UtilisateurId = utilisateurId;
        DateCreation = dateCreation;
        Statut = statut;
        DateNotification = dateNotification;
        DateExpiration = dateExpiration;
        DateCloture = dateCloture;
    }

    public int Id { get; private set; }
    public int LivreId { get; private set; }
    public string UtilisateurId { get; private set; } = string.Empty;
    public DateTimeOffset DateCreation { get; private set; }
    public StatutReservation Statut { get; private set; }
    public DateTimeOffset? DateNotification { get; private set; }
    public DateTimeOffset? DateExpiration { get; private set; }
    public DateTimeOffset? DateCloture { get; private set; }

    public bool EstActive => Statut is StatutReservation.EnAttente or StatutReservation.Disponible;

    public static Resultat<Reservation> Creer(
        int livreId,
        string utilisateurId,
        DateTimeOffset dateCreation)
    {
        if (string.IsNullOrWhiteSpace(utilisateurId))
        {
            return ErreursMetier.UtilisateurRequis;
        }

        if (livreId <= 0)
        {
            return ErreursMetier.ParametreInvalide;
        }

        return Resultat<Reservation>.Succes(
            new Reservation(0, livreId, utilisateurId, dateCreation));
    }

    /// <summary>Le livre est revenu : la réservation ouvre une fenêtre de retrait.</summary>
    public Resultat MarquerDisponible(DateTimeOffset maintenant)
    {
        if (Statut != StatutReservation.EnAttente)
        {
            return ErreursMetier.ReservationDejaTraitee;
        }

        Statut = StatutReservation.Disponible;
        DateNotification = maintenant;
        DateExpiration = maintenant.AddDays(DureeRetraitJours);
        return Resultat.Succes();
    }

    /// <summary>Le membre a emprunté le livre réservé.</summary>
    public Resultat Honorer(DateTimeOffset maintenant)
    {
        if (!EstActive)
        {
            return ErreursMetier.ReservationDejaTraitee;
        }

        Statut = StatutReservation.Honoree;
        DateCloture = maintenant;
        return Resultat.Succes();
    }

    public Resultat Annuler(DateTimeOffset maintenant)
    {
        if (!EstActive)
        {
            return ErreursMetier.ReservationDejaTraitee;
        }

        Statut = StatutReservation.Annulee;
        DateCloture = maintenant;
        return Resultat.Succes();
    }

    /// <summary>La fenêtre de retrait est dépassée : la réservation expire.</summary>
    public Resultat Expirer(DateTimeOffset maintenant)
    {
        if (Statut != StatutReservation.Disponible)
        {
            return ErreursMetier.ReservationDejaTraitee;
        }

        if (DateExpiration is null || DateExpiration > maintenant)
        {
            return ErreursMetier.ReservationNonExpirable;
        }

        Statut = StatutReservation.Expiree;
        DateCloture = maintenant;
        return Resultat.Succes();
    }
}
