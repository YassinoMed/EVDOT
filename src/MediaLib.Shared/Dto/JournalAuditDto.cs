namespace MediaLib.Shared.Dto;

using System.ComponentModel.DataAnnotations;

/// <summary>Filtres de consultation du journal d'audit.</summary>
public sealed record JournalAuditFiltre(
    string? Action = null,
    string? UtilisateurId = null,
    DateTimeOffset? Du = null,
    DateTimeOffset? Au = null,
    [Range(1, int.MaxValue, ErrorMessage = "La page doit être supérieure ou égale à 1.")] int Page = 1,
    [Range(1, 200, ErrorMessage = "La taille doit être comprise entre 1 et 200.")] int Taille = 50);

/// <summary>Entrée du journal d'audit.</summary>
public sealed record JournalAuditDto(
    int Id,
    string? UtilisateurId,
    string Action,
    string Entite,
    string? EntiteId,
    string? Details,
    DateTimeOffset Date,
    string? AdresseIp);
