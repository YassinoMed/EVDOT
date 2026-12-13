namespace MediaLib.Application.Ports;

/// <summary>État serveur d'une danse OAuth en cours (usage unique, durée de vie courte).</summary>
public sealed record EtatOauth(
    string Fournisseur,
    string Mode,
    string? UtilisateurId,
    string CodeVerificateur,
    string Nonce,
    string UrlRetour,
    DateTimeOffset Expire);

/// <summary>
/// Stockage de l'état OAuth (ADR 0020) : l'état n'est jamais stocké côté client seul ;
/// il est créé par le serveur au démarrage du flux, consommé une seule fois au rappel.
/// </summary>
public interface IEtatOauthStore
{
    Task EnregistrerAsync(string etat, EtatOauth etatOauth, CancellationToken ct = default);

    /// <summary>Retourne l'état s'il existe et le consomme immédiatement (usage unique).</summary>
    Task<EtatOauth?> ConsommerAsync(string etat, CancellationToken ct = default);
}
