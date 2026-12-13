namespace MediaLib.Application.Workflows;

using MediaLib.Domain;

/// <summary>
/// Validation d'un graphe de workflow (JSON) : JSON bien formé, types en liste
/// blanche, ids uniques, liens connus, exactement un `start`, aucun cycle,
/// tous les nœuds atteignables depuis le démarrage, `condition` à deux sorties
/// étiquetées vrai/faux, nœud final atteignable.
/// </summary>
public interface IWorkflowValidator
{
    Resultat<WorkflowGraphe> Valider(string grapheJson);
}
