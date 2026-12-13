namespace MediaLib.Application.Workflows;

using MediaLib.Domain;
using MediaLib.Domain.Workflows;

/// <summary>
/// Moteur d'exécution : consomme un message d'outbox (déclencheur), exécute le graphe
/// des définitions actives correspondantes (liste blanche d'actions, conditions,
/// délais planifiés, approbations humaines), avec reprise après crash et traçage.
/// </summary>
public interface IWorkflowRunner
{
    /// <summary>Traite un message d'outbox : démarre les runs des définitions actives
    /// dont le déclencheur correspond, puis exécute leurs graphes. Idempotent :
    /// un correlationId déjà traité ne redémarre pas de run.</summary>
    Task<Resultat> TraiterMessageAsync(OutboxMessage message, CancellationToken ct = default);

    /// <summary>Reprend les runs `EnCours` dont `ProchaineExecution` est échue (nœuds `delai`,
    /// reprise après crash) et expire les approbations dépassées.</summary>
    Task ReprendreRunsEchusAsync(CancellationToken ct = default);

    /// <summary>Reprend un run mis en pause par une approbation accordée.</summary>
    Task<Resultat> ReprendreApresApprobationAsync(Guid runId, CancellationToken ct = default);
}
