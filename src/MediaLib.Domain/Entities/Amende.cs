namespace MediaLib.Domain.Entities;

/// <summary>État de règlement d'une amende.</summary>
public enum StatutAmende
{
    Impayee = 0,
    Payee = 1,
    Annulee = 2,
}

/// <summary>
/// Amende de retard calculée au retour d'un emprunt : 0,50 € par jour commencé,
/// plafonnée à 15 €. Le montant est stocké en centimes pour rester exact en SQLite.
/// </summary>
public sealed class Amende
{
    public const int TarifJournalierCentimes = 50;
    public const int PlafondCentimes = 1500;

    private Amende()
    {
    }

    public Amende(
        int id,
        int empruntId,
        string utilisateurId,
        int montantCentimes,
        string motif,
        DateTimeOffset dateCreation,
        StatutAmende statut = StatutAmende.Impayee,
        DateTimeOffset? datePaiement = null)
    {
        if (string.IsNullOrWhiteSpace(utilisateurId))
        {
            throw new ArgumentException("L'identifiant utilisateur est requis.", nameof(utilisateurId));
        }

        if (montantCentimes <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(montantCentimes),
                "Le montant de l'amende doit être strictement positif.");
        }

        Id = id;
        EmpruntId = empruntId;
        UtilisateurId = utilisateurId;
        MontantCentimes = montantCentimes;
        Motif = motif;
        DateCreation = dateCreation;
        Statut = statut;
        DatePaiement = datePaiement;
    }

    public int Id { get; private set; }
    public int EmpruntId { get; private set; }
    public string UtilisateurId { get; private set; } = string.Empty;
    public int MontantCentimes { get; private set; }
    public string Motif { get; private set; } = string.Empty;
    public DateTimeOffset DateCreation { get; private set; }
    public StatutAmende Statut { get; private set; }
    public DateTimeOffset? DatePaiement { get; private set; }

    public decimal Montant => MontantCentimes / 100m;

    public bool EstPayable => Statut == StatutAmende.Impayee;

    public static Resultat<Amende> CreerPourRetard(
        int empruntId,
        string utilisateurId,
        DateTimeOffset dateRetourPrevue,
        DateTimeOffset dateRetourEffective,
        DateTimeOffset dateCreation)
    {
        if (dateRetourEffective <= dateRetourPrevue)
        {
            return ErreursMetier.AucuneAmende;
        }

        var jours = (int)Math.Ceiling((dateRetourEffective - dateRetourPrevue).TotalDays);
        var montant = Math.Min(jours * TarifJournalierCentimes, PlafondCentimes);

        return Resultat<Amende>.Succes(new Amende(
            0,
            empruntId,
            utilisateurId,
            montant,
            $"Retard de {jours} jour(s) sur l'emprunt n°{empruntId}.",
            dateCreation));
    }

    public Resultat Payer(DateTimeOffset maintenant)
    {
        if (Statut == StatutAmende.Payee)
        {
            return ErreursMetier.AmendeDejaPayee;
        }

        if (Statut == StatutAmende.Annulee)
        {
            return ErreursMetier.AmendeAnnulee;
        }

        Statut = StatutAmende.Payee;
        DatePaiement = maintenant;
        return Resultat.Succes();
    }

    public Resultat Annuler()
    {
        if (Statut == StatutAmende.Payee)
        {
            return ErreursMetier.AmendeDejaPayee;
        }

        if (Statut == StatutAmende.Annulee)
        {
            return ErreursMetier.AmendeAnnulee;
        }

        Statut = StatutAmende.Annulee;
        return Resultat.Succes();
    }
}
