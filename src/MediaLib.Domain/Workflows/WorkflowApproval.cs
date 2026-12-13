namespace MediaLib.Domain.Workflows;

/// <summary>Statuts d'une demande d'approbation humaine.</summary>
public enum StatutApprobationWorkflow
{
    EnAttente = 0,
    Approuvee = 1,
    Refusee = 2,
    Expiree = 3,
}

/// <summary>
/// Approbation humaine d'une étape sensible : décision tracée (qui, quand, pourquoi),
/// expiration automatique gérée par le dispatcher.
/// </summary>
public sealed class WorkflowApproval
{
    public const int CommentaireLongueurMax = 500;
    public const int DelaiExpirationJours = 7;

    private WorkflowApproval()
    {
    }

    public WorkflowApproval(
        Guid id,
        Guid workflowRunId,
        string etapeId,
        string roleApprobateur,
        DateTimeOffset dateCreation)
    {
        Id = id;
        WorkflowRunId = workflowRunId;
        EtapeId = etapeId;
        RoleApprobateur = roleApprobateur;
        Statut = StatutApprobationWorkflow.EnAttente;
        DateCreation = dateCreation;
        DateExpiration = dateCreation.AddDays(DelaiExpirationJours);
    }

    public Guid Id { get; private set; }
    public Guid WorkflowRunId { get; private set; }
    public string EtapeId { get; private set; } = string.Empty;
    public string RoleApprobateur { get; private set; } = string.Empty;
    public StatutApprobationWorkflow Statut { get; private set; }
    public string? Commentaire { get; private set; }
    public string? DecisionPar { get; private set; }
    public DateTimeOffset? DateDecision { get; private set; }
    public DateTimeOffset DateCreation { get; private set; }
    public DateTimeOffset DateExpiration { get; private set; }

    public static WorkflowApproval Creer(
        Guid workflowRunId,
        string etapeId,
        string roleApprobateur,
        DateTimeOffset maintenant) =>
        new(Guid.NewGuid(), workflowRunId, etapeId, roleApprobateur, maintenant);

    public Resultat Decider(bool approuvee, string decideurId, string? commentaire, DateTimeOffset maintenant)
    {
        if (Statut != StatutApprobationWorkflow.EnAttente)
        {
            return ErreursMetier.WorkflowApprobationDejaTraitee;
        }

        if (string.IsNullOrWhiteSpace(decideurId))
        {
            return ErreursMetier.UtilisateurRequis;
        }

        Statut = approuvee ? StatutApprobationWorkflow.Approuvee : StatutApprobationWorkflow.Refusee;
        DecisionPar = decideurId;
        Commentaire = string.IsNullOrWhiteSpace(commentaire)
            ? null
            : commentaire.Trim()[..Math.Min(commentaire.Trim().Length, CommentaireLongueurMax)];
        DateDecision = maintenant;
        return Resultat.Succes();
    }

    public Resultat Expirer(DateTimeOffset maintenant)
    {
        if (Statut != StatutApprobationWorkflow.EnAttente)
        {
            return ErreursMetier.WorkflowApprobationDejaTraitee;
        }

        if (maintenant < DateExpiration)
        {
            return ErreursMetier.WorkflowApprobationNonExpiree;
        }

        Statut = StatutApprobationWorkflow.Expiree;
        return Resultat.Succes();
    }

    public bool EstExpirée(DateTimeOffset maintenant) =>
        Statut == StatutApprobationWorkflow.EnAttente && maintenant >= DateExpiration;
}
