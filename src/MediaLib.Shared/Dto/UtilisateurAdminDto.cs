namespace MediaLib.Shared.Dto;

/// <summary>Utilisateur exposé à l'administration.</summary>
public sealed record UtilisateurAdminDto(
    string Id,
    string Email,
    string Nom,
    string Prenom,
    string NomComplet,
    IReadOnlyList<string> Roles,
    bool Actif,
    DateTimeOffset DateInscription,
    DateTimeOffset? LockoutEnd);
