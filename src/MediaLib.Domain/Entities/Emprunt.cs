namespace MediaLib.Domain.Entities;

/// <summary>
/// Emprunt d'un livre par un utilisateur.
/// Porte les invariants R3 (durée 21 jours) et R7 (retour unique).
/// R8 : « en retard » = non rendu ET DateRetourPrevue antérieure à maintenant (spécification de requête).
/// </summary>
public sealed class Emprunt
{
    public const int DureeJours = 21;
    public const int ProlongationsMax = 2;

    private Emprunt()
    {
    }

    /// <summary>Le constructeur garantit R3 : DateRetourPrevue = DateEmprunt + 21 jours.</summary>
    public Emprunt(
        int id,
        int livreId,
        string utilisateurId,
        DateTimeOffset dateEmprunt,
        int? exemplaireId = null)
    {
        if (string.IsNullOrWhiteSpace(utilisateurId))
        {
            throw new ArgumentException("L'identifiant utilisateur est requis.", nameof(utilisateurId));
        }

        Id = id;
        LivreId = livreId;
        UtilisateurId = utilisateurId;
        DateEmprunt = dateEmprunt;
        DateRetourPrevue = dateEmprunt.AddDays(DureeJours);
        DateRetourEffective = null;
        ExemplaireId = exemplaireId;
        NombreProlongations = 0;
    }

    public int Id { get; private set; }
    public int LivreId { get; private set; }
    public int? ExemplaireId { get; private set; }
    public string UtilisateurId { get; private set; } = string.Empty;
    public DateTimeOffset DateEmprunt { get; private set; }
    public DateTimeOffset DateRetourPrevue { get; private set; }
    public DateTimeOffset? DateRetourEffective { get; private set; }
    public int NombreProlongations { get; private set; }

    public bool EstEnCours => DateRetourEffective is null;

    /// <summary>Fabrique applicative : emprunt neuf (R1/R2 vérifiés par le service).</summary>
    public static Resultat<Emprunt> Creer(int livreId, string utilisateurId, DateTimeOffset dateEmprunt)
    {
        if (string.IsNullOrWhiteSpace(utilisateurId))
        {
            return ErreursMetier.UtilisateurRequis;
        }

        return Resultat<Emprunt>.Succes(new Emprunt(0, livreId, utilisateurId, dateEmprunt));
    }

    /// <summary>R7 : un retour n'est enregistrable qu'une seule fois (409 sinon).</summary>
    public Resultat Retourner(DateTimeOffset dateRetour)
    {
        if (DateRetourEffective is not null)
        {
            return ErreursMetier.DejaRendu;
        }

        DateRetourEffective = dateRetour;
        return Resultat.Succes();
    }

    /// <summary>R8 : en retard = non rendu et échéance dépassée.</summary>
    public bool EnRetard(DateTimeOffset maintenant)
        => DateRetourEffective is null && DateRetourPrevue < maintenant;

    public void AffecterExemplaire(int exemplaireId)
    {
        if (exemplaireId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(exemplaireId), "L'exemplaire est requis.");
        }

        ExemplaireId = exemplaireId;
    }

    /// <summary>
    /// Prolonge l'échéance de 21 jours. Refusé si l'emprunt est rendu, en retard,
    /// déjà prolongé deux fois ou si une réservation attend le livre.
    /// </summary>
    public Resultat Prolonger(DateTimeOffset maintenant, bool reservationEnAttente)
    {
        if (DateRetourEffective is not null)
        {
            return ErreursMetier.DejaRendu;
        }

        if (DateRetourPrevue < maintenant)
        {
            return ErreursMetier.EmpruntEnRetardProlongation;
        }

        if (NombreProlongations >= ProlongationsMax)
        {
            return ErreursMetier.LimiteProlongationsAtteinte;
        }

        if (reservationEnAttente)
        {
            return ErreursMetier.ReservationEnAttente;
        }

        NombreProlongations++;
        DateRetourPrevue = DateRetourPrevue.AddDays(DureeJours);
        return Resultat.Succes();
    }
}
