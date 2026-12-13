namespace MediaLib.Domain.Entities;

/// <summary>
/// Citation attachée à une réponse d'assistant. Les métadonnées de source sont
/// dénormalisées (pas de clé étrangère vers l'index) afin de survivre aux réindexations.
/// </summary>
public sealed class AssistantCitation
{
    public const int ExtraitLongueurMax = 400;

    private AssistantCitation()
    {
    }

    public AssistantCitation(
        Guid id,
        Guid messageId,
        Guid? chunkId,
        string typeSource,
        string sourceId,
        string titre,
        string? url,
        string extrait,
        double score)
    {
        if (messageId == Guid.Empty)
        {
            throw new ArgumentException("Le message est requis.", nameof(messageId));
        }

        if (string.IsNullOrWhiteSpace(typeSource))
        {
            throw new ArgumentException("Le type de source est requis.", nameof(typeSource));
        }

        if (string.IsNullOrWhiteSpace(sourceId))
        {
            throw new ArgumentException("L'identifiant de source est requis.", nameof(sourceId));
        }

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        MessageId = messageId;
        ChunkId = chunkId;
        TypeSource = typeSource;
        SourceId = sourceId;
        Titre = titre.Trim();
        Url = string.IsNullOrWhiteSpace(url) ? null : url.Trim();
        Extrait = Tronquer(extrait.Trim(), ExtraitLongueurMax);
        Score = score;
    }

    public Guid Id { get; private set; }

    public Guid MessageId { get; private set; }

    public Guid? ChunkId { get; private set; }

    public string TypeSource { get; private set; } = string.Empty;

    public string SourceId { get; private set; } = string.Empty;

    public string Titre { get; private set; } = string.Empty;

    public string? Url { get; private set; }

    public string Extrait { get; private set; } = string.Empty;

    public double Score { get; private set; }

    private static string Tronquer(string valeur, int longueurMax)
        => valeur.Length <= longueurMax ? valeur : valeur[..longueurMax];
}
