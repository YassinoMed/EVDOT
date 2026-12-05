namespace MediaLib.Domain.Entities;

/// <summary>État de modération d'un avis.</summary>
public enum StatutAvis
{
    EnAttente = 0,
    Approuve = 1,
    Refuse = 2,
}

/// <summary>
/// Avis d'un membre sur un livre. Seuls les avis approuvés sont visibles publiquement.
/// </summary>
public sealed class Avis
{
    public const int NoteMin = 1;
    public const int NoteMax = 5;
    public const int CommentaireLongueurMax = 1000;

    private Avis()
    {
    }

    public Avis(
        int id,
        int livreId,
        string utilisateurId,
        int note,
        string? commentaire,
        DateTimeOffset dateCreation,
        StatutAvis statut = StatutAvis.EnAttente,
        DateTimeOffset? dateModeration = null,
        string? moderePar = null)
    {
        if (string.IsNullOrWhiteSpace(utilisateurId))
        {
            throw new ArgumentException("L'identifiant utilisateur est requis.", nameof(utilisateurId));
        }

        if (livreId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(livreId), "Le livre est requis.");
        }

        if (note is < NoteMin or > NoteMax)
        {
            throw new ArgumentOutOfRangeException(nameof(note), "La note doit être comprise entre 1 et 5.");
        }

        var texte = commentaire?.Trim();
        if (texte is { Length: > CommentaireLongueurMax })
        {
            throw new ArgumentOutOfRangeException(
                nameof(commentaire),
                $"Le commentaire ne peut pas dépasser {CommentaireLongueurMax} caractères.");
        }

        Id = id;
        LivreId = livreId;
        UtilisateurId = utilisateurId;
        Note = note;
        Commentaire = string.IsNullOrWhiteSpace(texte) ? null : texte;
        DateCreation = dateCreation;
        Statut = statut;
        DateModeration = dateModeration;
        ModerePar = moderePar;
    }

    public int Id { get; private set; }
    public int LivreId { get; private set; }
    public string UtilisateurId { get; private set; } = string.Empty;
    public int Note { get; private set; }
    public string? Commentaire { get; private set; }
    public DateTimeOffset DateCreation { get; private set; }
    public StatutAvis Statut { get; private set; }
    public DateTimeOffset? DateModeration { get; private set; }
    public string? ModerePar { get; private set; }

    public bool EstVisiblePubliquement => Statut == StatutAvis.Approuve;

    public static Resultat<Avis> Creer(
        int livreId,
        string utilisateurId,
        int note,
        string? commentaire,
        DateTimeOffset dateCreation)
    {
        if (note is < NoteMin or > NoteMax)
        {
            return ErreursMetier.AvisNoteInvalide;
        }

        if (commentaire?.Trim().Length > CommentaireLongueurMax)
        {
            return ErreursMetier.AvisCommentaireTropLong;
        }

        return Resultat<Avis>.Succes(new Avis(
            0,
            livreId,
            utilisateurId,
            note,
            commentaire,
            dateCreation));
    }

    public Resultat Approuver(string moderateurId, DateTimeOffset maintenant)
    {
        if (Statut != StatutAvis.EnAttente)
        {
            return ErreursMetier.AvisDejaModere;
        }

        if (string.IsNullOrWhiteSpace(moderateurId))
        {
            return ErreursMetier.UtilisateurRequis;
        }

        Statut = StatutAvis.Approuve;
        DateModeration = maintenant;
        ModerePar = moderateurId;
        return Resultat.Succes();
    }

    public Resultat Refuser(string moderateurId, DateTimeOffset maintenant)
    {
        if (Statut != StatutAvis.EnAttente)
        {
            return ErreursMetier.AvisDejaModere;
        }

        if (string.IsNullOrWhiteSpace(moderateurId))
        {
            return ErreursMetier.UtilisateurRequis;
        }

        Statut = StatutAvis.Refuse;
        DateModeration = maintenant;
        ModerePar = moderateurId;
        return Resultat.Succes();
    }
}
