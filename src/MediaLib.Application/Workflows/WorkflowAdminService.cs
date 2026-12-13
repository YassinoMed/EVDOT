namespace MediaLib.Application.Workflows;

using MediaLib.Application.Ports;
using MediaLib.Domain;
using MediaLib.Domain.Workflows;

/// <summary>Administration des définitions de workflow (Admin) : CRUD, validation, activation.</summary>
public interface IWorkflowAdminService
{
    Task<Resultat<IReadOnlyList<WorkflowDefinition>>> ListerAsync(CancellationToken ct = default);

    Task<Resultat<WorkflowDefinition>> CreerAsync(
        string cle,
        string nom,
        string? description,
        string declencheur,
        string grapheJson,
        string createurId,
        CancellationToken ct = default);

    Task<Resultat<WorkflowDefinition>> ModifierAsync(
        Guid id,
        string nom,
        string? description,
        string declencheur,
        string grapheJson,
        CancellationToken ct = default);

    Task<Resultat<WorkflowDefinition>> ActiverAsync(Guid id, CancellationToken ct = default);

    Task<Resultat<WorkflowDefinition>> DesactiverAsync(Guid id, CancellationToken ct = default);

    /// <summary>Déclenche manuellement un workflow (simulation/pilotage) via l'outbox.</summary>
    Task<Resultat<bool>> ExecuterManuellementAsync(
        Guid id,
        string payloadJson,
        string createurId,
        CancellationToken ct = default);
}

public sealed class WorkflowAdminService : IWorkflowAdminService
{
    private readonly IWorkflowStore _definitions;
    private readonly IWorkflowValidator _validateur;
    private readonly IOutboxStore _outbox;
    private readonly IClock _clock;

    public WorkflowAdminService(
        IWorkflowStore definitions,
        IWorkflowValidator validateur,
        IOutboxStore outbox,
        IClock clock)
    {
        _definitions = definitions;
        _validateur = validateur;
        _outbox = outbox;
        _clock = clock;
    }

    public async Task<Resultat<IReadOnlyList<WorkflowDefinition>>> ListerAsync(
        CancellationToken ct = default) =>
        Resultat<IReadOnlyList<WorkflowDefinition>>.Succes(
            await _definitions.ListerAsync(ct).ConfigureAwait(false));

    public async Task<Resultat<WorkflowDefinition>> CreerAsync(
        string cle,
        string nom,
        string? description,
        string declencheur,
        string grapheJson,
        string createurId,
        CancellationToken ct = default)
    {
        if (await _definitions.CleExisteAsync(cle, ct).ConfigureAwait(false))
        {
            return Resultat<WorkflowDefinition>.Echec(ErreursMetier.WorkflowCleDejaUtilisee);
        }

        var validation = _validateur.Valider(grapheJson);
        if (!validation.EstSucces)
        {
            return Resultat<WorkflowDefinition>.Echec(validation.Erreur!);
        }

        var definition = WorkflowDefinition.Creer(
            cle, nom, description, declencheur, grapheJson, createurId, _clock.UtcNow);
        await _definitions.AjouterAsync(definition, ct).ConfigureAwait(false);
        return Resultat<WorkflowDefinition>.Succes(definition);
    }

    public async Task<Resultat<WorkflowDefinition>> ModifierAsync(
        Guid id,
        string nom,
        string? description,
        string declencheur,
        string grapheJson,
        CancellationToken ct = default)
    {
        var definition = await _definitions.TrouverParIdAsync(id, ct).ConfigureAwait(false);
        if (definition is null)
        {
            return Resultat<WorkflowDefinition>.Echec(ErreursMetier.WorkflowIntrouvable);
        }

        var validation = _validateur.Valider(grapheJson);
        if (!validation.EstSucces)
        {
            return Resultat<WorkflowDefinition>.Echec(validation.Erreur!);
        }

        var modification = definition.Modifier(nom, description, declencheur, grapheJson, _clock.UtcNow);
        if (!modification.EstSucces)
        {
            return Resultat<WorkflowDefinition>.Echec(modification.Erreur!);
        }

        await _definitions.EnregistrerAsync(definition, ct).ConfigureAwait(false);
        return Resultat<WorkflowDefinition>.Succes(definition);
    }

    public async Task<Resultat<WorkflowDefinition>> ActiverAsync(
        Guid id,
        CancellationToken ct = default)
    {
        var definition = await _definitions.TrouverParIdAsync(id, ct).ConfigureAwait(false);
        if (definition is null)
        {
            return Resultat<WorkflowDefinition>.Echec(ErreursMetier.WorkflowIntrouvable);
        }

        // L'activation revalide systématiquement le graphe (défense en profondeur).
        var validation = _validateur.Valider(definition.GrapheJson);
        if (!validation.EstSucces)
        {
            return Resultat<WorkflowDefinition>.Echec(validation.Erreur!);
        }

        var activation = definition.Activer(_clock.UtcNow);
        if (!activation.EstSucces)
        {
            return Resultat<WorkflowDefinition>.Echec(activation.Erreur!);
        }

        await _definitions.EnregistrerAsync(definition, ct).ConfigureAwait(false);
        return Resultat<WorkflowDefinition>.Succes(definition);
    }

    public async Task<Resultat<WorkflowDefinition>> DesactiverAsync(
        Guid id,
        CancellationToken ct = default)
    {
        var definition = await _definitions.TrouverParIdAsync(id, ct).ConfigureAwait(false);
        if (definition is null)
        {
            return Resultat<WorkflowDefinition>.Echec(ErreursMetier.WorkflowIntrouvable);
        }

        var desactivation = definition.Desactiver(_clock.UtcNow);
        if (!desactivation.EstSucces)
        {
            return Resultat<WorkflowDefinition>.Echec(desactivation.Erreur!);
        }

        await _definitions.EnregistrerAsync(definition, ct).ConfigureAwait(false);
        return Resultat<WorkflowDefinition>.Succes(definition);
    }

    public async Task<Resultat<bool>> ExecuterManuellementAsync(
        Guid id,
        string payloadJson,
        string createurId,
        CancellationToken ct = default)
    {
        var definition = await _definitions.TrouverParIdAsync(id, ct).ConfigureAwait(false);
        if (definition is null)
        {
            return Resultat<bool>.Echec(ErreursMetier.WorkflowIntrouvable);
        }

        if (definition.Statut != StatutDefinitionWorkflow.Active)
        {
            return Resultat<bool>.Echec(ErreursMetier.WorkflowNonActive);
        }

        var message = await _outbox.EnfilerAsync(
            definition.Declencheur,
            definition.Id.ToString(),
            payloadJson,
            $"manuel:{createurId}:{Guid.NewGuid():N}",
            ct).ConfigureAwait(false);
        if (message is null)
        {
            return Resultat<bool>.Echec(ErreursMetier.WorkflowOutboxDejaTraitee);
        }

        return Resultat<bool>.Succes(true);
    }
}
