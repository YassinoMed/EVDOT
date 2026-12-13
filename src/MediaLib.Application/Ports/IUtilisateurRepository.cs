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
}
