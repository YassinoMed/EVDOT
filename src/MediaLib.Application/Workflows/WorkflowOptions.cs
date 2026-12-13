namespace MediaLib.Application.Workflows;

/// <summary>Options du dispatcher d'outbox et du moteur d'exécution (section `Workflows`).</summary>
public sealed class WorkflowOptions
{
    /// <summary>Périodicité de polling de l'outbox, en secondes.</summary>
    public int DelaiPollSecondes { get; init; } = 15;

    /// <summary>Nombre maximum de messages traités par cycle.</summary>
    public int LotMaximum { get; init; } = 10;

    /// <summary>Active ou désactive le dispatcher (coupe-circuit d'exploitation).</summary>
    public bool DispatcherActif { get; init; } = true;
}
