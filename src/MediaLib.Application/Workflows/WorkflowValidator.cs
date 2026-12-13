namespace MediaLib.Application.Workflows;

using System.Text.Json;
using MediaLib.Domain;

public sealed class WorkflowValidator : IWorkflowValidator
{
    private static readonly JsonSerializerOptions OptionsJson = new(JsonSerializerDefaults.Web);

    public Resultat<WorkflowGraphe> Valider(string grapheJson)
    {
        ElementGraphe? element;
        try
        {
            element = JsonSerializer.Deserialize<ElementGraphe>(grapheJson, OptionsJson);
        }
        catch (JsonException exception)
        {
            return Resultat<WorkflowGraphe>.Echec(new ErreurMetier(
                "workflow-graphe-invalide", "Graphe de workflow invalide",
                $"JSON invalide : {exception.Message}", 400));
        }

        if (element?.Noeuds is not { Count: > 0 } noeudsBruts)
        {
            return Resultat<WorkflowGraphe>.Echec(new ErreurMetier(
                "workflow-graphe-invalide", "Graphe de workflow invalide",
                "Le graphe doit contenir au moins un nœud.", 400));
        }

        var noeuds = new List<NoeudWorkflow>(noeudsBruts.Count);
        foreach (var noeud in noeudsBruts)
        {
            if (string.IsNullOrWhiteSpace(noeud.Id) || noeud.Type is null
                || !TypesNoeudsWorkflow.Tous.Contains(noeud.Type, StringComparer.Ordinal))
            {
                return Resultat<WorkflowGraphe>.Echec(new ErreurMetier(
                    "workflow-graphe-invalide", "Graphe de workflow invalide",
                    $"Nœud invalide ou type non autorisé : « {noeud.Id} » ({noeud.Type}).", 400));
            }

            noeuds.Add(new NoeudWorkflow(
                noeud.Id.Trim(),
                noeud.Type,
                noeud.Parametres ?? new Dictionary<string, string>()));
        }

        var liens = (element.Liens ?? [])
            .Select(lien => new LienWorkflow(lien.De?.Trim() ?? string.Empty, lien.Vers?.Trim() ?? string.Empty, lien.Etiquette))
            .ToList();

        var ids = noeuds.Select(noeud => noeud.Id).ToHashSet(StringComparer.Ordinal);
        if (ids.Count != noeuds.Count)
        {
            return Resultat<WorkflowGraphe>.Echec(new ErreurMetier(
                "workflow-graphe-invalide", "Graphe de workflow invalide",
                "Les identifiants de nœuds doivent être uniques.", 400));
        }

        foreach (var lien in liens)
        {
            if (!ids.Contains(lien.De) || !ids.Contains(lien.Vers))
            {
                return Resultat<WorkflowGraphe>.Echec(new ErreurMetier(
                    "workflow-graphe-invalide", "Graphe de workflow invalide",
                    $"Lien vers un nœud inconnu : {lien.De} → {lien.Vers}.", 400));
            }
        }

        var demarrages = noeuds.Where(noeud => noeud.Type == TypesNoeudsWorkflow.Demarrage).ToList();
        if (demarrages.Count != 1)
        {
            return Resultat<WorkflowGraphe>.Echec(new ErreurMetier(
                "workflow-graphe-invalide", "Graphe de workflow invalide",
                "Le graphe doit contenir exactement un nœud `start`.", 400));
        }

        var startId = demarrages[0].Id;
        foreach (var noeud in noeuds.Where(noeud => noeud.Type == TypesNoeudsWorkflow.Condition))
        {
            var sorties = liens.Where(lien => lien.De == noeud.Id).ToList();
            var etiquettes = sorties.Select(lien => lien.Etiquette?.ToLowerInvariant()).ToHashSet();
            if (sorties.Count != 2
                || !(etiquettes.Contains("vrai") && etiquettes.Contains("faux")))
            {
                return Resultat<WorkflowGraphe>.Echec(new ErreurMetier(
                    "workflow-graphe-invalide", "Graphe de workflow invalide",
                    $"Le nœud condition « {noeud.Id} » doit avoir deux sorties étiquetées `vrai` et `faux`.", 400));
            }
        }

        // Aucun cycle : parcours DFS depuis start.
        var adjacence = liens
            .GroupBy(lien => lien.De)
            .ToDictionary(groupe => groupe.Key, groupe => groupe.Select(lien => lien.Vers).ToList());
        var visites = new HashSet<string>(StringComparer.Ordinal);
        var enPile = new HashSet<string>(StringComparer.Ordinal);
        if (ContientCycle(startId, adjacence, visites, enPile))
        {
            return Resultat<WorkflowGraphe>.Echec(new ErreurMetier(
                "workflow-graphe-invalide", "Graphe de workflow invalide",
                "Le graphe contient un cycle.", 400));
        }

        var atteignables = new HashSet<string>(StringComparer.Ordinal);
        MarquerAtteignables(startId, adjacence, atteignables);
        var inatteignables = ids.Except(atteignables).ToList();
        if (inatteignables.Count > 0)
        {
            return Resultat<WorkflowGraphe>.Echec(new ErreurMetier(
                "workflow-graphe-invalide", "Graphe de workflow invalide",
                $"Nœuds inatteignables depuis le démarrage : {string.Join(", ", inatteignables)}.", 400));
        }

        if (!noeuds.Any(noeud => noeud.Type == TypesNoeudsWorkflow.Fin && atteignables.Contains(noeud.Id)))
        {
            return Resultat<WorkflowGraphe>.Echec(new ErreurMetier(
                "workflow-graphe-invalide", "Graphe de workflow invalide",
                "Aucun nœud `end` atteignable : le workflow ne se termine jamais.", 400));
        }

        return Resultat<WorkflowGraphe>.Succes(new WorkflowGraphe(
            element.Declencheur?.Trim() ?? string.Empty,
            noeuds,
            liens));
    }

    private static bool ContientCycle(
        string noeud,
        Dictionary<string, List<string>> adjacence,
        HashSet<string> visites,
        HashSet<string> enPile)
    {
        if (!visites.Add(noeud))
        {
            return enPile.Contains(noeud);
        }

        enPile.Add(noeud);
        foreach (var successeur in adjacence.GetValueOrDefault(noeud) ?? [])
        {
            if (ContientCycle(successeur, adjacence, visites, enPile))
            {
                return true;
            }
        }

        enPile.Remove(noeud);
        return false;
    }

    private static void MarquerAtteignables(
        string noeud,
        Dictionary<string, List<string>> adjacence,
        HashSet<string> atteignables)
    {
        if (!atteignables.Add(noeud))
        {
            return;
        }

        foreach (var successeur in adjacence.GetValueOrDefault(noeud) ?? [])
        {
            MarquerAtteignables(successeur, adjacence, atteignables);
        }
    }

    private sealed class ElementGraphe
    {
        public string? Declencheur { get; set; }
        public List<NoeudBrut>? Noeuds { get; set; }
        public List<LienBrut>? Liens { get; set; }
    }

    private sealed class NoeudBrut
    {
        public string? Id { get; set; }
        public string? Type { get; set; }
        public Dictionary<string, string>? Parametres { get; set; }
    }

    private sealed class LienBrut
    {
        public string? De { get; set; }
        public string? Vers { get; set; }
        public string? Etiquette { get; set; }
    }
}
