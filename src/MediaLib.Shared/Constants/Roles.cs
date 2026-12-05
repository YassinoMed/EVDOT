namespace MediaLib.Shared.Constants;

/// <summary>
/// Rôles applicatifs. Noms métier en français.
/// </summary>
public static class Roles
{
    public const string Membre = "Membre";
    public const string Bibliothecaire = "Bibliothecaire";
    public const string Admin = "Admin";

    public static readonly string[] Tous = { Membre, Bibliothecaire, Admin };
}
