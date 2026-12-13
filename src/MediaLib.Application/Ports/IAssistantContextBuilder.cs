namespace MediaLib.Application.Ports;

/// <summary>Section de contexte injectée dans le prompt (identifiée S# index, P# personnel, A# admin, D# live base de données).</summary>
public sealed record AssistantContextSection(string Id, string Titre, string Contenu);

/// <summary>Contexte dynamique construit à chaque question : données personnelles du demandeur, agrégats admin et disponibilités live.</summary>
public sealed record AssistantContext(IReadOnlyList<AssistantContextSection> Sections);

/// <summary>
/// Construit le contexte non indexé : données personnelles (emprunts, favoris, amendes,
/// statistiques) strictement limitées à l'utilisateur authentifié, agrégats admin sans identité,
/// et — pour les livres cités par la recherche RAG (<paramref name="livresMentionnes"/>) — une
/// section [D#] de disponibilités lues EN DIRECT dans la base de données, source de vérité
/// pour le stock (l'index [S#] n'est qu'un instantané de la dernière réindexation).
/// Aucune donnée d'un autre utilisateur ne peut entrer dans le prompt.
/// </summary>
public interface IAssistantContextBuilder
{
    Task<AssistantContext> ConstruireAsync(
        string utilisateurId,
        bool estAdmin,
        IReadOnlyList<int> livresMentionnes,
        CancellationToken ct = default);
}
