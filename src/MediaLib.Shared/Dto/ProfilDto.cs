namespace MediaLib.Shared.Dto;

/// <summary>
/// Profil utilisateur exposé aux appelants authentifiés.
/// </summary>
public record ProfilDto(string Id, string Email, string Nom, string Prenom, string Role, bool Actif);
