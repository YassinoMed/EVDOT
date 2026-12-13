namespace MediaLib.Domain.Workflows;

/// <summary>Statuts d'un message d'outbox.</summary>
public enum StatutOutbox
{
    EnAttente = 0,
    Traite = 1,
    Dead = 2,
}

/// <summary>
/// Message d'outbox écrit **dans la transaction métier** puis consommé par le
/// dispatcher (aucun événement perdu). Idempotence par (Type, AggregateId) en attente.
/// </summary>
public sealed class OutboxMessage
{
    public const int PayloadLongueurMax = 8_000;
    public const int TentativesMax = 3;

    private OutboxMessage()
    {
    }

    public OutboxMessage(
        Guid id,
        string type,
        string aggregateId,
        string payloadJson,
        string correlationId,
        DateTimeOffset occurredOn)
    {
        if (string.IsNullOrWhiteSpace(type))
        {
            throw new ArgumentException("Le type d'événement est requis.", nameof(type));
        }

        if (string.IsNullOrWhiteSpace(aggregateId))
        {
            throw new ArgumentException("L'identifiant d'agrégat est requis.", nameof(aggregateId));
        }

        if (string.IsNullOrWhiteSpace(payloadJson) || payloadJson.Length > PayloadLongueurMax)
        {
            throw new ArgumentException(
                $"Le payload JSON est requis ({PayloadLongueurMax} caractères max.).", nameof(payloadJson));
        }

        Id = id;
        Type = type.Trim();
        AggregateId = aggregateId.Trim();
        PayloadJson = payloadJson;
        CorrelationId = correlationId;
        Statut = StatutOutbox.EnAttente;
        Tentatives = 0;
        OccurredOn = occurredOn;
    }

    public Guid Id { get; private set; }
    public string Type { get; private set; } = string.Empty;
    public string AggregateId { get; private set; } = string.Empty;
    public string PayloadJson { get; private set; } = string.Empty;
    public string CorrelationId { get; private set; } = string.Empty;
    public StatutOutbox Statut { get; private set; }
    public int Tentatives { get; private set; }
    public string? DerniereErreur { get; private set; }
    public DateTimeOffset OccurredOn { get; private set; }
    public DateTimeOffset? ProcessedOn { get; private set; }

    public static OutboxMessage Enfiler(
        string type,
        string aggregateId,
        string payloadJson,
        string correlationId,
        DateTimeOffset maintenant) =>
        new(Guid.NewGuid(), type, aggregateId, payloadJson, correlationId, maintenant);

    public void MarquerTraitee(DateTimeOffset maintenant)
    {
        Statut = StatutOutbox.Traite;
        ProcessedOn = maintenant;
    }

    /// <summary>Échec de traitement : comptabilise une tentative, passe en Dead après le maximum.</summary>
    public Resultat MarquerEchec(string erreur, DateTimeOffset maintenant)
    {
        if (Statut != StatutOutbox.EnAttente)
        {
            return ErreursMetier.WorkflowOutboxDejaTraitee;
        }

        Tentatives++;
        DerniereErreur = string.IsNullOrWhiteSpace(erreur)
            ? null
            : erreur.Trim()[..Math.Min(erreur.Trim().Length, 300)];
        if (Tentatives >= TentativesMax)
        {
            Statut = StatutOutbox.Dead;
        }

        ProcessedOn = Statut == StatutOutbox.Dead ? maintenant : null;
        return Resultat.Succes();
    }
}
