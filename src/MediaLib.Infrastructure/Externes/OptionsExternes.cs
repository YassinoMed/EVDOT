namespace MediaLib.Infrastructure.Externes;

/// <summary>Configuration des fournisseurs d'authentification externes (ADR 0020).</summary>
public sealed class OptionsExternes
{
    public const string SectionName = "Authentification:Externe";

    /// <summary>URL publique du hôte BFF : les rappels des fournisseurs y arrivent.</summary>
    public string RetourBaseUrl { get; init; } = "https://localhost:5082";

    public FournisseurExternesOptions Google { get; init; } = new();

    public FournisseurExternesOptions GitHub { get; init; } = new();

    /// <summary>Durée de vie de l'état serveur (usage unique).</summary>
    public int DureeEtatMinutes { get; init; } = 10;
}

public sealed class FournisseurExternesOptions
{
    public string ClientId { get; init; } = string.Empty;

    public string ClientSecret { get; init; } = string.Empty;
}
