namespace MediaLib.Application.Services.AuthExternes;

using MediaLib.Application.Ports;
using MediaLib.Domain;
using MediaLib.Shared.Dto;

/// <summary>Authentification et liaison par fournisseurs externes (ADR 0020, Phase 4.5).</summary>
public interface IAuthentificationExterneService
{
    /// <summary>Construit l'URL d'autorisation du fournisseur (mode connexion).</summary>
    Task<Resultat<DemandeAutorisationExterne>> DemarrerConnexionAsync(
        string fournisseur,
        string urlRetour,
        CancellationToken ct = default);

    /// <summary>Construit l'URL d'autorisation en mode liaison pour le membre authentifié.</summary>
    Task<Resultat<DemandeAutorisationExterne>> DemarrerLiaisonAsync(
        string utilisateurId,
        string fournisseur,
        string urlRetour,
        CancellationToken ct = default);

    /// <summary>Traite le rappel : connexion (jetons) ou liaison selon le mode de l'état.</summary>
    Task<Resultat<ResultatConnexionExterne>> TerminerAsync(
        string code,
        string etat,
        CancellationToken ct = default);

    /// <summary>Liste les identités externes rattachées et l'état du mot de passe local.</summary>
    Task<Resultat<ComptesExternesDto>> ComptesAsync(string utilisateurId, CancellationToken ct = default);

    /// <summary>Détache une identité externe (refusé si dernière méthode d'authentification).</summary>
    Task<Resultat<bool>> DeLierAsync(string utilisateurId, string fournisseur, CancellationToken ct = default);
}
