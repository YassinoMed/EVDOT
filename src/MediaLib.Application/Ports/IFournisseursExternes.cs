namespace MediaLib.Application.Ports;

using MediaLib.Domain;

/// <summary>Identité externe vérifiée par un fournisseur (Google OIDC / GitHub OAuth).</summary>
public sealed record IdentiteExterne(
    string Fournisseur,
    string CleFournisseur,
    string Email,
    bool EmailVerifie,
    string? Nom,
    string? Prenom);

/// <summary>Rappel consommé : identité vérifiée + mode + url de retour issus de l'état serveur.</summary>
public sealed record RappelExterne(
    IdentiteExterne Identite,
    string Mode,
    string? UtilisateurIdLiaison,
    string UrlRetour);

/// <summary>URL d'autorisation construite pour un fournisseur, avec l'état opaque à conserver.</summary>
public sealed record DemandeAutorisationExterne(string UrlAutorisation, string Etat);

/// <summary>
/// Abstraction des fournisseurs d'authentification externes (ADR 0020) : construction
/// de l'URL d'autorisation (state + nonce + PKCE quand supporté) puis échange du code
/// contre une identité vérifiée. L'état (usage unique) est consommé côté implémentation ;
/// il porte le fournisseur, le mode (connexion/liaison), l'utilisateur de liaison et
/// l'URL de retour. Aucun secret ne traverse cette interface.
/// </summary>
public interface IFournisseursExternes
{
    /// <summary>Indique si le fournisseur est pris en charge et configuré.</summary>
    bool EstConfigure(string fournisseur);

    /// <summary>Construit l'URL d'autorisation (mode connexion) et enregistre l'état côté serveur.</summary>
    Task<Resultat<DemandeAutorisationExterne>> DemarrerAsync(
        string fournisseur,
        string urlRetour,
        CancellationToken ct = default);

    /// <summary>Construit l'URL d'autorisation (mode liaison pour l'utilisateur donné).</summary>
    Task<Resultat<DemandeAutorisationExterne>> DemarrerLiaisonAsync(
        string fournisseur,
        string utilisateurId,
        string urlRetour,
        CancellationToken ct = default);

    /// <summary>
    /// Échange le code d'autorisation contre une identité vérifiée : consomme l'état
    /// (usage unique), valide issuer/audience/nonce (Google) ou le jeton d'accès + e-mail
    /// primaire vérifié (GitHub).
    /// </summary>
    Task<Resultat<RappelExterne>> TerminerAsync(string code, string etat, CancellationToken ct = default);
}
