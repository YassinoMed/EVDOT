namespace MediaLib.Web.Client.Components.Assistant;

using MediaLib.Shared.Dto;

/// <summary>
/// Constat objectif d'une génération observée dans le banc d'essai admin.
/// Aucune note inventée : uniquement des mesures disponibles côté client.
/// </summary>
public sealed record AssistantEvaluationSession(
    Guid Id,
    string Question,
    DateTimeOffset CreeLe,
    string? Fournisseur,
    string? Modele,
    int? LatenceMs,
    int? JetonsEntree,
    int? JetonsSortie,
    IReadOnlyList<string> Marqueurs,
    IReadOnlyList<string> MarqueursInconnus,
    int Citations,
    int Sources,
    int LiensCliquables,
    int LiensRejetes,
    bool ReponseVide)
{
    public bool CitationsSansLien => LiensRejetes > 0;

    public static AssistantEvaluationSession Depuis(
        string question,
        AssistantReponse reponse,
        DateTimeOffset maintenant)
    {
        ArgumentNullException.ThrowIfNull(question);
        ArgumentNullException.ThrowIfNull(reponse);

        var citations = reponse.Citations ?? [];
        var marqueurs = AssistantMarkdownParser.ExtraireMarqueurs(reponse.Reponse);
        var connus = citations
            .Select(citation => citation.SourceId)
            .ToHashSet(StringComparer.Ordinal);

        return new AssistantEvaluationSession(
            Guid.NewGuid(),
            question,
            maintenant,
            reponse.Fournisseur,
            reponse.Modele,
            reponse.LatenceMs,
            reponse.JetonsEntree,
            reponse.JetonsSortie,
            marqueurs,
            marqueurs
                .Where(marqueur => !connus.Contains(marqueur) && !connus.Contains(marqueur.Trim('[', ']')))
                .ToList(),
            citations.Count,
            reponse.Sources?.Count ?? 0,
            citations.Count(citation => AssistantLinkPolicy.Resoudre(citation) is not null),
            citations.Count(citation => AssistantLinkPolicy.Resoudre(citation) is null),
            string.IsNullOrWhiteSpace(reponse.Reponse));
    }
}
