namespace MediaLib.Application.Workflows;

using MediaLib.Domain.Workflows;

public interface IWorkflowStore
{
    Task<WorkflowDefinition?> TrouverParIdAsync(Guid id, CancellationToken ct = default);
    Task<WorkflowDefinition?> TrouverActiveParDeclencheurAsync(string declencheur, CancellationToken ct = default);
    Task<IReadOnlyList<WorkflowDefinition>> ListerAsync(CancellationToken ct = default);
    Task AjouterAsync(WorkflowDefinition definition, CancellationToken ct = default);
    /// <summary>Enregistre les changements d'état (activation/désactivation/édition).</summary>
    Task EnregistrerAsync(WorkflowDefinition definition, CancellationToken ct = default);
    Task<bool> CleExisteAsync(string cle, CancellationToken ct = default);
}

public interface IWorkflowRunStore
{
    Task<WorkflowRun?> TrouverParIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<WorkflowRun>> ListerAsync(Guid? workflowDefinitionId, CancellationToken ct = default);
    Task<IReadOnlyList<WorkflowRun>> RunsAReprendreAsync(DateTimeOffset maintenant, CancellationToken ct = default);
    Task<bool> CorrelationIdExisteAsync(string correlationId, CancellationToken ct = default);
    Task AjouterAsync(WorkflowRun run, CancellationToken ct = default);
    Task EnregistrerAsync(WorkflowRun run, CancellationToken ct = default);
}

public interface IWorkflowApprovalStore
{
    Task<WorkflowApproval?> TrouverParIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<WorkflowApproval>> EnAttenteAsync(CancellationToken ct = default);
    Task<IReadOnlyList<WorkflowApproval>> ParRunAsync(Guid workflowRunId, CancellationToken ct = default);
    Task AjouterAsync(WorkflowApproval approbation, CancellationToken ct = default);
    Task EnregistrerAsync(WorkflowApproval approbation, CancellationToken ct = default);
}

public interface IOutboxStore
{
    /// <summary>Enfile un message dans la transaction métier de l'appelant. Idempotent :
    /// un message (Type, AggregateId) encore `EnAttente` n'est pas doublé.</summary>
    Task<OutboxMessage?> EnfilerAsync(
        string type,
        string aggregateId,
        string payloadJson,
        string correlationId,
        CancellationToken ct = default);

    Task<IReadOnlyList<OutboxMessage>> EnAttenteAsync(int maximum, CancellationToken ct = default);
    Task EnregistrerAsync(OutboxMessage message, CancellationToken ct = default);
}
