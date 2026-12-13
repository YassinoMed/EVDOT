namespace MediaLib.Domain.Workflows;

/// <summary>Statuts du cycle de vie d'une définition de workflow.</summary>
public enum StatutDefinitionWorkflow
{
    Brouillon = 0,
    Active = 1,
    Desactivee = 2,
}

/// <summary>
/// Définition versionnée d'un workflow : déclencheur + graphe (JSON validé)
/// + métadonnées d'exploitation. L'activation exige un graphe validé.
/// </summary>
public sealed class WorkflowDefinition
{
    public const int CleLongueurMax = 64;
    public const int NomLongueurMax = 120;
    public const int GrapheLongueurMax = 65_536;

    private WorkflowDefinition()
    {
    }

    public WorkflowDefinition(
        Guid id,
        string cle,
        string nom,
        string description,
        int version,
        StatutDefinitionWorkflow statut,
        string declencheur,
        string grapheJson,
        string creeParUtilisateurId,
        DateTimeOffset dateCreation,
        DateTimeOffset dateMiseAJour)
    {
        if (cle is null || cle.Trim().Length is < 2 or > CleLongueurMax)
        {
            throw new ArgumentException($"La clé doit contenir entre 2 et {CleLongueurMax} caractères.", nameof(cle));
        }

        if (string.IsNullOrWhiteSpace(nom) || nom.Trim().Length > NomLongueurMax)
        {
            throw new ArgumentException($"Le nom est requis ({NomLongueurMax} caractères max.).", nameof(nom));
        }

        if (version < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(version), "La version doit être >= 1.");
        }

        if (string.IsNullOrWhiteSpace(declencheur))
        {
            throw new ArgumentException("Le déclencheur est requis.", nameof(declencheur));
        }

        if (string.IsNullOrWhiteSpace(grapheJson) || grapheJson.Length > GrapheLongueurMax)
        {
            throw new ArgumentException(
                $"Le graphe JSON est requis ({GrapheLongueurMax} caractères max.).", nameof(grapheJson));
        }

        Id = id;
        Cle = cle.Trim();
        Nom = nom.Trim();
        Description = description?.Trim();
        Version = version;
        Statut = statut;
        Declencheur = declencheur.Trim();
        GrapheJson = grapheJson;
        CreeParUtilisateurId = creeParUtilisateurId;
        DateCreation = dateCreation;
        DateMiseAJour = dateMiseAJour;
    }

    public Guid Id { get; private set; }
    public string Cle { get; private set; } = string.Empty;
    public string Nom { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public int Version { get; private set; }
    public StatutDefinitionWorkflow Statut { get; private set; }
    public string Declencheur { get; private set; } = string.Empty;
    public string GrapheJson { get; private set; } = string.Empty;
    public string CreeParUtilisateurId { get; private set; } = string.Empty;
    public DateTimeOffset DateCreation { get; private set; }
    public DateTimeOffset DateMiseAJour { get; private set; }

    public static WorkflowDefinition Creer(
        string cle,
        string nom,
        string? description,
        string declencheur,
        string grapheJson,
        string creeParUtilisateurId,
        DateTimeOffset maintenant) =>
        new(Guid.NewGuid(), cle, nom, description ?? string.Empty, 1, StatutDefinitionWorkflow.Brouillon,
            declencheur, grapheJson, creeParUtilisateurId, maintenant, maintenant);

    /// <summary>Mise à jour autorisée uniquement sur un workflow non actif (sinon nouvelle version).</summary>
    public Resultat Modifier(string nom, string? description, string declencheur, string grapheJson, DateTimeOffset maintenant)
    {
        if (Statut == StatutDefinitionWorkflow.Active)
        {
            return ErreursMetier.WorkflowActiveNonModifiable;
        }

        var remplacee = new WorkflowDefinition(
            Id, Cle, nom, description ?? string.Empty, Version, Statut, declencheur, grapheJson,
            CreeParUtilisateurId, DateCreation, maintenant);
        CopierDepuis(remplacee);
        return Resultat.Succes();
    }

    public Resultat Activer(DateTimeOffset maintenant)
    {
        if (Statut == StatutDefinitionWorkflow.Active)
        {
            return ErreursMetier.WorkflowDejaActive;
        }

        Statut = StatutDefinitionWorkflow.Active;
        DateMiseAJour = maintenant;
        return Resultat.Succes();
    }

    public Resultat Desactiver(DateTimeOffset maintenant)
    {
        if (Statut != StatutDefinitionWorkflow.Active)
        {
            return ErreursMetier.WorkflowNonActive;
        }

        Statut = StatutDefinitionWorkflow.Desactivee;
        DateMiseAJour = maintenant;
        return Resultat.Succes();
    }

    private void CopierDepuis(WorkflowDefinition autre)
    {
        Nom = autre.Nom;
        Description = autre.Description;
        Declencheur = autre.Declencheur;
        GrapheJson = autre.GrapheJson;
        DateMiseAJour = autre.DateMiseAJour;
    }
}
