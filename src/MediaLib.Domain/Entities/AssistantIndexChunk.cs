namespace MediaLib.Domain.Entities;

/// <summary>
/// Fragment indexé pour la recherche sémantique de l'assistant.
/// Un fragment correspond à un document source (livre, auteur, catégorie).
/// Aucune donnée personnelle n'est stockée ici : l'index est strictement public.
/// </summary>
public sealed class AssistantIndexChunk
{
    public const int ContenuLongueurMax = 2000;
    public const int TitreLongueurMax = 200;

    private AssistantIndexChunk()
    {
    }

    public AssistantIndexChunk(
        Guid id,
        string typeSource,
        string sourceId,
        string titre,
        string contenu,
        string? url,
        string contenuHash,
        float[] vecteur,
        DateTimeOffset misAJourLe)
    {
        if (string.IsNullOrWhiteSpace(typeSource))
        {
            throw new ArgumentException("Le type de source est requis.", nameof(typeSource));
        }

        if (string.IsNullOrWhiteSpace(sourceId))
        {
            throw new ArgumentException("L'identifiant de source est requis.", nameof(sourceId));
        }

        if (string.IsNullOrWhiteSpace(contenuHash))
        {
            throw new ArgumentException("L'empreinte de contenu est requise.", nameof(contenuHash));
        }

        ArgumentNullException.ThrowIfNull(vecteur);

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        TypeSource = typeSource;
        SourceId = sourceId;
        Titre = Tronquer(titre.Trim(), TitreLongueurMax);
        Contenu = Tronquer(contenu.Trim(), ContenuLongueurMax);
        Url = string.IsNullOrWhiteSpace(url) ? null : url.Trim();
        ContenuHash = contenuHash;
        Vecteur = vecteur;
        MisAJourLe = misAJourLe;
        Actif = true;
    }

    public Guid Id { get; private set; }

    public string TypeSource { get; private set; } = string.Empty;

    public string SourceId { get; private set; } = string.Empty;

    public string Titre { get; private set; } = string.Empty;

    public string Contenu { get; private set; } = string.Empty;

    public string? Url { get; private set; }

    public string ContenuHash { get; private set; } = string.Empty;

    public float[] Vecteur { get; private set; } = [];

    public int Dimensions => Vecteur.Length;

    public DateTimeOffset MisAJourLe { get; private set; }

    public bool Actif { get; private set; }

    /// <summary>Met à jour le fragment sans changer son identité, pour une réindexation stable.</summary>
    public void MettreAJour(
        string titre,
        string contenu,
        string? url,
        string contenuHash,
        float[] vecteur,
        DateTimeOffset misAJourLe)
    {
        if (string.IsNullOrWhiteSpace(contenuHash))
        {
            throw new ArgumentException("L'empreinte de contenu est requise.", nameof(contenuHash));
        }

        Titre = Tronquer(titre.Trim(), TitreLongueurMax);
        Contenu = Tronquer(contenu.Trim(), ContenuLongueurMax);
        Url = string.IsNullOrWhiteSpace(url) ? null : url.Trim();
        ContenuHash = contenuHash;
        MisAJourLe = misAJourLe;
        Actif = true;
        DefinirVecteur(vecteur);
    }

    /// <summary>Attache le vecteur d'embedding produit par le fournisseur (indexation).</summary>
    public void DefinirVecteur(float[] vecteur)
    {
        ArgumentNullException.ThrowIfNull(vecteur);
        if (vecteur.Length == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(vecteur), "Le vecteur ne peut pas être vide.");
        }

        Vecteur = vecteur;
    }

    private static string Tronquer(string valeur, int longueurMax)
        => valeur.Length <= longueurMax ? valeur : valeur[..longueurMax];
}
