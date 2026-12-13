namespace MediaLib.Application.Ports;

using MediaLib.Domain.Entities;

/// <summary>Accès aux utilisateurs et à leurs rôles.</summary>
public interface IUtilisateurRepository
{
    Task<Utilisateur?> TrouverParEmailAsync(string email, CancellationToken ct = default);
    Task<Utilisateur?> TrouverParIdAsync(string id, CancellationToken ct = default);
    Task<IReadOnlyList<Utilisateur>> ListerAsync(CancellationToken ct = default);
    Task<IReadOnlyList<string>> RolesAsync(string utilisateurId, CancellationToken ct = default);
    Task<bool> VerifierMotDePasseAsync(Utilisateur utilisateur, string motDePasse, CancellationToken ct = default);
    Task CreerAsync(Utilisateur utilisateur, string motDePasse, CancellationToken ct = default);
    Task RemplacerRolesAsync(string utilisateurId, IReadOnlyCollection<string> roles, CancellationToken ct = default);
    Task DefinirActivationAsync(string utilisateurId, bool actif, CancellationToken ct = default);
    Task MettreAJourProfilAsync(Utilisateur utilisateur, CancellationToken ct = default);
    Task ChangerMotDePasseAsync(string utilisateurId, string nouveauMotDePasse, CancellationToken ct = default);
    Task<int> CompterAsync(CancellationToken ct = default);
    Task<bool> DeuxFacteursActifAsync(string utilisateurId, CancellationToken ct = default);
    Task<string?> ObtenirSecretTotpAsync(string utilisateurId, CancellationToken ct = default);
    Task DefinirSecretTotpAsync(string utilisateurId, string secret, CancellationToken ct = default);
    Task ActiverDeuxFacteursAsync(string utilisateurId, CancellationToken ct = default);
    Task DesactiverDeuxFacteursAsync(string utilisateurId, CancellationToken ct = default);

    // ---- Logins externes (Phase 4.5 : Google OIDC / GitHub OAuth, table AspNetUserLogins) ----

    /// <summary>Crée un compte sans mot de passe (inscription via fournisseur externe vérifié).</summary>
    Task CreerSansMotDePasseAsync(Utilisateur utilisateur, CancellationToken ct = default);

    /// <summary>Rattache une identité externe (provider + clé) au compte ; l'unicité est garantie par la base.</summary>
    Task AjouterLoginAsync(string utilisateurId, string fournisseur, string cleFournisseur, CancellationToken ct = default);

    /// <summary>Détache une identité externe d'un compte.</summary>
    Task RetirerLoginAsync(string fournisseur, string cleFournisseur, CancellationToken ct = default);

    /// <summary>Logins externes rattachés à un compte (fournisseur, clé, nom affiché).</summary>
    Task<IReadOnlyList<(string Fournisseur, string CleFournisseur, string? NomAffiche)>> LoginsAsync(
        string utilisateurId, CancellationToken ct = default);

    /// <summary>Retourne le compte rattaché à cette identité externe, s'il existe.</summary>
    Task<(string? UtilisateurId, string? NomAffiche)> TrouverParLoginAsync(
        string fournisseur, string cleFournisseur, CancellationToken ct = default);

    /// <summary>Indique si le compte possède un mot de passe local (garde de déliaison).</summary>
    Task<bool> AUnMotDePasseAsync(string utilisateurId, CancellationToken ct = default);

    Task SupprimerAsync(string utilisateurId, CancellationToken ct = default);
}
