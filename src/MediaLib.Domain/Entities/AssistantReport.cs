namespace MediaLib.Domain.Entities;

/// <summary>État de traitement d'un signalement assistant.</summary>
public enum StatutSignalementAssistant
{
    Ouvert = 0,
    Traite = 1,
    Rejete = 2,
}

/// <summary>
/// Signalement d'un message d'assistant par son propriétaire.
/// Ne contient jamais le contenu de la conversation : seul le motif rédigé
/// par l'utilisateur est visible par l'administration.
/// </summary>
public sealed class AssistantReport
{
    public const int MotifLongueurMax = 500;
    public const int DecisionLongueurMax = 500;

    private AssistantReport()
    {
    }

    public AssistantReport(
        Guid id,
        Guid conversationId,
        Guid messageId,
        string utilisateurId,
        string motif,
        DateTimeOffset creeLe)
    {
        if (conversationId == Guid.Empty)
        {
            throw new ArgumentException("La conversation est requise.", nameof(conversationId));
        }

        if (messageId == Guid.Empty)
        {
            throw new ArgumentException("Le message est requis.", nameof(messageId));
        }

        if (string.IsNullOrWhiteSpace(utilisateurId))
        {
            throw new ArgumentException("L'identifiant utilisateur est requis.", nameof(utilisateurId));
        }

        if (string.IsNullOrWhiteSpace(motif))
        {
            throw new ArgumentException("Le motif est requis.", nameof(motif));
        }

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        ConversationId = conversationId;
        MessageId = messageId;
        UtilisateurId = utilisateurId;
        Motif = Tronquer(motif.Trim(), MotifLongueurMax);
        Statut = StatutSignalementAssistant.Ouvert;
        CreeLe = creeLe;
    }

    public Guid Id { get; private set; }

    public Guid ConversationId { get; private set; }

    public Guid MessageId { get; private set; }

    public string UtilisateurId { get; private set; } = string.Empty;

    public string Motif { get; private set; } = string.Empty;

    public StatutSignalementAssistant Statut { get; private set; }

    public DateTimeOffset CreeLe { get; private set; }

    public DateTimeOffset? TraiteLe { get; private set; }

    public string? TraitePar { get; private set; }

    public string? Decision { get; private set; }

    public bool AppartientA(string utilisateurId)
        => string.Equals(UtilisateurId, utilisateurId, StringComparison.Ordinal);

    public Resultat Traiter(string traitePar, string decision, StatutSignalementAssistant statut, DateTimeOffset maintenant)
    {
        if (Statut != StatutSignalementAssistant.Ouvert)
        {
            return ErreursMetier.AssistantSignalementDejaTraite;
        }

        if (string.IsNullOrWhiteSpace(traitePar))
        {
            return ErreursMetier.UtilisateurRequis;
        }

        Statut = statut;
        TraiteLe = maintenant;
        TraitePar = traitePar;
        Decision = Tronquer(decision.Trim(), DecisionLongueurMax);
        return Resultat.Succes();
    }

    private static string Tronquer(string valeur, int longueurMax)
        => valeur.Length <= longueurMax ? valeur : valeur[..longueurMax];
}
