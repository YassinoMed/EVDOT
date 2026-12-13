namespace MediaLib.Shared.Dto;

/// <summary>Recommandation explicable produite par le moteur hybride (MediaLib 3.0).</summary>
public sealed record RecommandationAvancee(
    int LivreId,
    string Titre,
    string Auteur,
    string Categorie,
    double Score,
    IReadOnlyList<string> Explications,
    IReadOnlyDictionary<string, double> ScoresDetailles);

/// <summary>Résultat d'une requête de recommandation, avec version du modèle et état cold-start.</summary>
public sealed record RecommandationsResultat(
    string VersionModele,
    bool DemarrageAFroid,
    IReadOnlyList<RecommandationAvancee> Items);
