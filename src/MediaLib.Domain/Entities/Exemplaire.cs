namespace MediaLib.Domain.Entities;

/// <summary>État physique d'un exemplaire.</summary>
public enum EtatExemplaire
{
    Disponible = 0,
    Emprunte = 1,
    Reserve = 2,
    Perdu = 3,
    Retire = 4,
}

/// <summary>
/// Exemplaire physique d'un livre, identifié par un code-barres unique.
/// L'inventaire est optionnel : un livre peut conserver un stock agrégé sans exemplaires.
/// </summary>
public sealed class Exemplaire
{
    private Exemplaire()
    {
    }

    public Exemplaire(
        int id,
        int livreId,
        string codeBarres,
        EtatExemplaire etat,
        string? emplacement,
        DateTimeOffset dateAcquisition)
    {
        if (livreId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(livreId), "Le livre est requis.");
        }

        if (string.IsNullOrWhiteSpace(codeBarres))
        {
            throw new ArgumentException("Le code-barres est requis.", nameof(codeBarres));
        }

        Id = id;
        LivreId = livreId;
        CodeBarres = codeBarres.Trim();
        Etat = etat;
        Emplacement = emplacement?.Trim();
        DateAcquisition = dateAcquisition;
    }

    public int Id { get; private set; }
    public int LivreId { get; private set; }
    public string CodeBarres { get; private set; } = string.Empty;
    public EtatExemplaire Etat { get; private set; }
    public string? Emplacement { get; private set; }
    public DateTimeOffset DateAcquisition { get; private set; }

    public bool EstDisponible => Etat == EtatExemplaire.Disponible;

    public static Resultat<Exemplaire> Creer(
        int livreId,
        string codeBarres,
        string? emplacement,
        DateTimeOffset dateAcquisition)
    {
        if (string.IsNullOrWhiteSpace(codeBarres))
        {
            return ErreursMetier.ExemplaireCodeRequis;
        }

        return Resultat<Exemplaire>.Succes(new Exemplaire(
            0,
            livreId,
            codeBarres,
            EtatExemplaire.Disponible,
            emplacement,
            dateAcquisition));
    }

    public Resultat Emprunter()
    {
        if (Etat != EtatExemplaire.Disponible)
        {
            return ErreursMetier.ExemplaireIndisponible;
        }

        Etat = EtatExemplaire.Emprunte;
        return Resultat.Succes();
    }

    public Resultat Retourner()
    {
        if (Etat != EtatExemplaire.Emprunte)
        {
            return ErreursMetier.ExemplaireEtatInvalide;
        }

        Etat = EtatExemplaire.Disponible;
        return Resultat.Succes();
    }

    public Resultat Reserver()
    {
        if (Etat != EtatExemplaire.Disponible)
        {
            return ErreursMetier.ExemplaireIndisponible;
        }

        Etat = EtatExemplaire.Reserve;
        return Resultat.Succes();
    }

    public Resultat DeclarerPerdu()
    {
        if (Etat is EtatExemplaire.Perdu or EtatExemplaire.Retire)
        {
            return ErreursMetier.ExemplaireEtatInvalide;
        }

        Etat = EtatExemplaire.Perdu;
        return Resultat.Succes();
    }

    public Resultat Retirer()
    {
        if (Etat == EtatExemplaire.Emprunte)
        {
            return ErreursMetier.ExemplaireEmprunte;
        }

        if (Etat == EtatExemplaire.Retire)
        {
            return ErreursMetier.ExemplaireEtatInvalide;
        }

        Etat = EtatExemplaire.Retire;
        return Resultat.Succes();
    }

    public Resultat RemettreEnService()
    {
        if (Etat is EtatExemplaire.Emprunte or EtatExemplaire.Disponible)
        {
            return ErreursMetier.ExemplaireEtatInvalide;
        }

        Etat = EtatExemplaire.Disponible;
        return Resultat.Succes();
    }

    public void Deplacer(string? emplacement)
    {
        Emplacement = string.IsNullOrWhiteSpace(emplacement) ? null : emplacement.Trim();
    }
}
