namespace MediaLib.Shared.Dto;

/// <summary>Représentation d'un auteur.</summary>
public sealed record AuteurDto(int Id, string Nom, string Prenom, string? Biographie, string NomComplet);
