namespace MediaLib.Application.Workflows;

/// <summary>Graphe de workflow désérialisé et validé.</summary>
public sealed record NoeudWorkflow(string Id, string Type, IReadOnlyDictionary<string, string> Parametres);

public sealed record LienWorkflow(string De, string Vers, string? Etiquette);

public sealed record WorkflowGraphe(
    string Declencheur,
    IReadOnlyList<NoeudWorkflow> Noeuds,
    IReadOnlyList<LienWorkflow> Liens)
{
    public NoeudWorkflow? Noeud(string id) => Noeuds.FirstOrDefault(noeud => noeud.Id == id);

    public IReadOnlyList<LienWorkflow> LiensSortants(string noeudId) =>
        Liens.Where(lien => lien.De == noeudId).ToList();
}

/// <summary>
/// Types de nœuds autorisés (liste blanche — toute autre valeur est rejetée à la validation).
/// </summary>
public static class TypesNoeudsWorkflow
{
    public const string Demarrage = "start";
    public const string Condition = "condition";
    public const string Notification = "action.notification";
    public const string Audit = "action.audit";
    public const string Approbation = "action.approval";
    public const string Delai = "delai";
    public const string Fin = "end";

    public static readonly string[] Tous =
    [
        Demarrage, Condition, Notification, Audit, Approbation, Delai, Fin,
    ];
}
