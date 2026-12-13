namespace MediaLib.Shared.Dto;

/// <summary>Comptes externes rattachés à un profil (Phase 4.5).</summary>
public sealed record ComptesExternesDto(
    bool MotDePasseActif,
    IReadOnlyList<CompteExterneDto> Comptes);

/// <summary>Identité externe rattachée.</summary>
public sealed record CompteExterneDto(
    string Fournisseur,
    string NomAffiche);

/// <summary>Résultat d'un rappel d'authentification externe : connexion (jetons) ou liaison.</summary>
public sealed record ResultatConnexionExterne(
    string Mode,
    TokenResponse? Jetons,
    string UrlRetour);
