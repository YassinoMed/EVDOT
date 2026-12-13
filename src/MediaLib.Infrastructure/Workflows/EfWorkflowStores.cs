namespace MediaLib.Infrastructure.Workflows;

using MediaLib.Application.Workflows;
using MediaLib.Domain.Workflows;
using MediaLib.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

public sealed class EfWorkflowStore : IWorkflowStore
{
    private readonly AppDbContext _db;

    public EfWorkflowStore(AppDbContext db) => _db = db;

    public Task<WorkflowDefinition?> TrouverParIdAsync(Guid id, CancellationToken ct = default) =>
        _db.WorkflowDefinitions.FirstOrDefaultAsync(definition => definition.Id == id, ct);

    public Task<WorkflowDefinition?> TrouverActiveParDeclencheurAsync(
        string declencheur,
        CancellationToken ct = default) =>
        _db.WorkflowDefinitions
            .AsNoTracking()
            .Where(definition =>
                definition.Declencheur == declencheur
                && definition.Statut == StatutDefinitionWorkflow.Active)
            .OrderByDescending(definition => definition.Version)
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<WorkflowDefinition>> ListerAsync(CancellationToken ct = default)
    {
        var definitions = await _db.WorkflowDefinitions
            .AsNoTracking()
            .OrderBy(definition => definition.Cle)
            .ThenByDescending(definition => definition.Version)
            .ToListAsync(ct)
            .ConfigureAwait(false);
        return definitions;
    }

    public Task AjouterAsync(WorkflowDefinition definition, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(definition);
        _db.WorkflowDefinitions.Add(definition);
        return Task.CompletedTask;
    }

    public Task EnregistrerAsync(WorkflowDefinition definition, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(definition);
        _db.WorkflowDefinitions.Update(definition);
        return Task.CompletedTask;
    }

    public Task<bool> CleExisteAsync(string cle, CancellationToken ct = default) =>
        _db.WorkflowDefinitions.AnyAsync(definition => definition.Cle == cle, ct);
}

public sealed class EfWorkflowRunStore : IWorkflowRunStore
{
    private readonly AppDbContext _db;

    public EfWorkflowRunStore(AppDbContext db) => _db = db;

    public Task<WorkflowRun?> TrouverParIdAsync(Guid id, CancellationToken ct = default) =>
        _db.WorkflowRuns.FirstOrDefaultAsync(run => run.Id == id, ct);

    public async Task<IReadOnlyList<WorkflowRun>> ListerAsync(
        Guid? workflowDefinitionId,
        CancellationToken ct = default)
    {
        var requete = _db.WorkflowRuns.AsNoTracking();
        if (workflowDefinitionId is { } id)
        {
            requete = requete.Where(run => run.WorkflowDefinitionId == id);
        }

        var runs = await requete
            .OrderByDescending(run => run.DateCreation)
            .Take(100)
            .ToListAsync(ct)
            .ConfigureAwait(false);
        return runs;
    }

    public async Task<IReadOnlyList<WorkflowRun>> RunsAReprendreAsync(
        DateTimeOffset maintenant,
        CancellationToken ct = default)
    {
        var runs = await _db.WorkflowRuns
            .Where(run =>
                (run.Statut == StatutRunWorkflow.EnCours
                    && run.ProchaineExecution != null
                    && run.ProchaineExecution <= maintenant)
                || run.Statut == StatutRunWorkflow.Echec)
            .OrderBy(run => run.DateMiseAJour)
            .Take(50)
            .ToListAsync(ct)
            .ConfigureAwait(false);
        return runs;
    }

    public Task<bool> CorrelationIdExisteAsync(string correlationId, CancellationToken ct = default) =>
        _db.WorkflowRuns.AnyAsync(run => run.CorrelationId == correlationId, ct);

    public Task AjouterAsync(WorkflowRun run, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(run);
        _db.WorkflowRuns.Add(run);
        return Task.CompletedTask;
    }

    public Task EnregistrerAsync(WorkflowRun run, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(run);
        _db.WorkflowRuns.Update(run);
        return Task.CompletedTask;
    }
}

public sealed class EfWorkflowApprovalStore : IWorkflowApprovalStore
{
    private readonly AppDbContext _db;

    public EfWorkflowApprovalStore(AppDbContext db) => _db = db;

    public Task<WorkflowApproval?> TrouverParIdAsync(Guid id, CancellationToken ct = default) =>
        _db.WorkflowApprovals.FirstOrDefaultAsync(approbation => approbation.Id == id, ct);

    public async Task<IReadOnlyList<WorkflowApproval>> EnAttenteAsync(CancellationToken ct = default)
    {
        var approbations = await _db.WorkflowApprovals
            .AsNoTracking()
            .Where(approbation => approbation.Statut == StatutApprobationWorkflow.EnAttente)
            .ToListAsync(ct)
            .ConfigureAwait(false);
        return approbations;
    }

    public async Task<IReadOnlyList<WorkflowApproval>> ParRunAsync(
        Guid workflowRunId,
        CancellationToken ct = default)
    {
        var approbations = await _db.WorkflowApprovals
            .AsNoTracking()
            .Where(approbation => approbation.WorkflowRunId == workflowRunId)
            .ToListAsync(ct)
            .ConfigureAwait(false);
        return approbations;
    }

    public Task AjouterAsync(WorkflowApproval approbation, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(approbation);
        _db.WorkflowApprovals.Add(approbation);
        return Task.CompletedTask;
    }

    public Task EnregistrerAsync(WorkflowApproval approbation, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(approbation);
        _db.WorkflowApprovals.Update(approbation);
        return Task.CompletedTask;
    }
}

public sealed class EfOutboxStore : IOutboxStore
{
    private readonly AppDbContext _db;

    public EfOutboxStore(AppDbContext db) => _db = db;

    public async Task<OutboxMessage?> EnfilerAsync(
        string type,
        string aggregateId,
        string payloadJson,
        string correlationId,
        CancellationToken ct = default)
    {
        // Idempotence : un message du même type/agrégat encore en attente n'est pas doublé.
        var enAttente = await _db.OutboxMessages.AnyAsync(message =>
            message.Type == type
            && message.AggregateId == aggregateId
            && message.Statut == StatutOutbox.EnAttente, ct).ConfigureAwait(false);
        if (enAttente)
        {
            return null;
        }

        var message = OutboxMessage.Enfiler(type, aggregateId, payloadJson, correlationId, DateTimeOffset.UtcNow);
        _db.OutboxMessages.Add(message);
        return message;
    }

    public async Task<IReadOnlyList<OutboxMessage>> EnAttenteAsync(
        int maximum,
        CancellationToken ct = default)
    {
        var messages = await _db.OutboxMessages
            .Where(message =>
                message.Statut == StatutOutbox.EnAttente
                && message.OccurredOn <= DateTimeOffset.UtcNow)
            .OrderBy(message => message.OccurredOn)
            .Take(maximum)
            .ToListAsync(ct)
            .ConfigureAwait(false);
        return messages;
    }

    public Task EnregistrerAsync(OutboxMessage message, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(message);
        _db.OutboxMessages.Update(message);
        return Task.CompletedTask;
    }
}
