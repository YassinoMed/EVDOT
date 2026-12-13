namespace MediaLib.Application.Recommendations;

/// <summary>
/// Pondérations du moteur de recommandation hybride (ADR 0018).
/// Chaque composante est normalisée dans [0..1] ; un signal indisponible retire
/// son poids du total (re-normalisation), il ne compte jamais comme un zéro.
/// </summary>
public sealed class RecommandationOptions
{
    public const string SectionName = "Recommandations";

    /// <summary>Version du modèle exposée dans les réponses (traçabilité).</summary>
    public string VersionModele { get; init; } = "hybride-1.0";

    /// <summary>Poids du signal contenu (affinités catégories/auteurs de l'historique).</summary>
    public double PoidsContenu { get; init; } = 0.35;

    /// <summary>Poids du signal collaboratif (co-emprunts entre lecteurs).</summary>
    public double PoidsCollaboratif { get; init; } = 0.25;

    /// <summary>Poids du signal popularité (emprunts cumulés du fonds).</summary>
    public double PoidsPopularite { get; init; } = 0.20;

    /// <summary>Poids du signal sémantique (cosinus avec le profil de lecture).</summary>
    public double PoidsSemantique { get; init; } = 0.20;

    /// <summary>Nombre maximum de recommandations retournées par défaut.</summary>
    public int LimiteDefaut { get; init; } = 6;

    /// <summary>Limite de lecture de l'index vectoriel (alignée sur l'assistant : 2 000 fragments).</summary>
    public int TailleMaxIndex { get; init; } = 2000;

    /// <summary>Plancher de score : en dessous, la recommandation n'est pas proposée.</summary>
    public double SeuilScore { get; init; } = 0.01;
}
