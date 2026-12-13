namespace MediaLib.Domain.Workflows;

/// <summary>Statuts d'exécution d'un run.</summary>
public enum StatutRunWorkflow
{
    EnCours = 0,
    Reussi = 1,
    Echec = 2,
    EnAttenteApprobation = 3,
}

/// <summary>
/// Exécution persistée d'un workflow : état par nœud, reprise après crash via
/// `ProchaineExecution` (run EnCours + échéance passée = à reprendre par le dispatcher).
/// </summary>
public sealed class WorkflowRun
{
    public const int ErreurLongueurMax = 500;

    private WorkflowRun()
    {
    }

    public WorkflowRun(
        Guid id,
        Guid workflowDefinitionId,
        string declencheur,
        string payloadJson,
        string correlationId,
        DateTimeOffset dateCreation)
    {
        if (string.IsNullOrWhiteSpace(payloadJson))
        {
            throw new ArgumentException("Le payload est requis.", nameof(payloadJson));
        }

        Id = id;
        WorkflowDefinitionId = workflowDefinitionId;
        Declencheur = declencheur;
        PayloadJson = payloadJson;
        CorrelationId = correlationId;
        Statut = StatutRunWorkflow.EnCours;
        Tentatives = 0;
        EtapeCourante = "start";
        DateCreation = dateCreation;
        DateMiseAJour = dateCreation;
    }

    public Guid Id { get; private set; }
    public Guid WorkflowDefinitionId { get; private set; }
    public string Declencheur { get; private set; } = string.Empty;
    public string PayloadJson { get; private set; } = string.Empty;
    public string CorrelationId { get; private set; } = string.Empty;
    public StatutRunWorkflow Statut { get; private set; }
    public int Tentatives { get; private set; }
    public string EtapeCourante { get; private set; } = string.Empty;
    public string? Erreur { get; private set; }
    public DateTimeOffset? ProchaineExecution { get; private set; }
    public DateTimeOffset DateCreation { get; private set; }
    public DateTimeOffset DateMiseAJour { get; private set; }

    public static WorkflowRun Demarrer(
        Guid workflowDefinitionId,
        string declencheur,
        string payloadJson,
        string correlationId,
        DateTimeOffset maintenant) =>
        new(Guid.NewGuid(), workflowDefinitionId, declencheur, payloadJson, correlationId, maintenant);

    public void AtteindreEtape(string etapeId, DateTimeOffset maintenant)
    {
        EtapeCourante = etapeId;
        DateMiseAJour = maintenant;
    }

    /// <summary>Nœud `delai` : le run est replanifié, repris par le dispatcher à l'échéance.</summary>
    public void PlanifierReprise(DateTimeOffset echeance, DateTimeOffset maintenant)
    {
        ProchaineExecution = echeance;
        DateMiseAJour = maintenant;
    }

    public void Reussir(DateTimeOffset maintenant)
    {
        Statut = StatutRunWorkflow.Reussi;
        Erreur = null;
        ProchaineExecution = null;
        DateMiseAJour = maintenant;
    }

    public Resultat Echouer(string erreur, DateTimeOffset maintenant)
    {
        if (Statut is StatutRunWorkflow.Reussi)
        {
            return ErreursMetier.WorkflowRunDejaTermine;
        }

        Tentatives++;
        Statut = StatutRunWorkflow.Echec;
        Erreur = string.IsNullOrWhiteSpace(erreur)
            ? null
            : erreur.Trim()[..Math.Min(erreur.Trim().Length, ErreurLongueurMax)];
        DateMiseAJour = maintenant;
        return Resultat.Succes();
    }

    public void MettreEnAttenteApprobation(DateTimeOffset maintenant)
    {
        Statut = StatutRunWorkflow.EnAttenteApprobation;
        ProchaineExecution = null;
        DateMiseAJour = maintenant;
    }

    public void Reprendre(DateTimeOffset maintenant)
    {
        Statut = StatutRunWorkflow.EnCours;
        DateMiseAJour = maintenant;
    }

    /// <summary>Retour d'échec après crash : réinitialise l'exécution (reprise par le dispatcher).</summary>
    public void ReprendreApresCrash(DateTimeOffset maintenant) => Reprendre(maintenant);
}
