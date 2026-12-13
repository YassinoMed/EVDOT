namespace MediaLib.Shared.Dto;

using System.ComponentModel.DataAnnotations;

/// <summary>Question posée à l'assistant, éventuellement rattachée à une conversation existante.</summary>
public sealed record AssistantQuestion
{
    [Required(ErrorMessage = "La question est requise.")]
    [StringLength(2000, MinimumLength = 2, ErrorMessage = "La question doit contenir entre 2 et 2000 caractères.")]
    public string Message { get; init; } = string.Empty;

    public Guid? ConversationId { get; init; }
}

/// <summary>Source traçable citée ou consultée par l'assistant.</summary>
public sealed record AssistantSourceDto(
    string Id,
    string Type,
    string SourceId,
    string Titre,
    string? Url,
    string Extrait);

/// <summary>Citation effectivement utilisée dans la réponse.</summary>
public sealed record AssistantCitationDto(
    string SourceId,
    string Type,
    string Titre,
    string? Url,
    string Extrait);

/// <summary>
/// Réponse de l'assistant à une question. Les métadonnées de génération sont
/// optionnelles pour rester rétrocompatibles avec les clients existants.
/// </summary>
public sealed record AssistantReponse(
    Guid ConversationId,
    Guid MessageId,
    string Reponse,
    string Fournisseur,
    IReadOnlyList<AssistantSourceDto> Sources,
    IReadOnlyList<AssistantCitationDto> Citations,
    DateTimeOffset CreeLe,
    string? Modele = null,
    int? JetonsEntree = null,
    int? JetonsSortie = null,
    int? LatenceMs = null);

/// <summary>Résumé d'une conversation pour la liste de l'utilisateur.</summary>
public sealed record AssistantConversationResume(
    Guid Id,
    string Titre,
    DateTimeOffset MisAJourLe,
    int Messages);

/// <summary>
/// Message d'une conversation (vue propriétaire). Les métadonnées de génération
/// sont absentes pour les messages utilisateur et optionnelles pour rester
/// rétrocompatibles.
/// </summary>
public sealed record AssistantMessageDto(
    Guid Id,
    string Role,
    string Contenu,
    DateTimeOffset CreeLe,
    IReadOnlyList<AssistantCitationDto> Citations,
    string? Fournisseur = null,
    string? Modele = null,
    int? JetonsEntree = null,
    int? JetonsSortie = null,
    int? LatenceMs = null);

/// <summary>Détail complet d'une conversation.</summary>
public sealed record AssistantConversationDetail(
    Guid Id,
    string Titre,
    DateTimeOffset CreeLe,
    DateTimeOffset MisAJourLe,
    IReadOnlyList<AssistantMessageDto> Messages);

/// <summary>Signalement d'un message d'assistant par son propriétaire.</summary>
public sealed record SignalementAssistantRequest
{
    [Required(ErrorMessage = "Le motif est requis.")]
    [StringLength(500, MinimumLength = 5, ErrorMessage = "Le motif doit contenir entre 5 et 500 caractères.")]
    public string Motif { get; init; } = string.Empty;
}

/// <summary>Décision sur un signalement (administration).</summary>
public sealed record TraiterSignalementRequest
{
    [Required(ErrorMessage = "La décision est requise.")]
    [RegularExpression("^(traite|rejete)$", ErrorMessage = "La décision doit être 'traite' ou 'rejete'.")]
    public string Decision { get; init; } = string.Empty;

    [StringLength(500, ErrorMessage = "Le commentaire doit contenir au maximum 500 caractères.")]
    public string? Commentaire { get; init; }
}

/// <summary>Signalement visible par l'administration (jamais le contenu de la conversation).</summary>
public sealed record AssistantSignalementDto(
    Guid Id,
    Guid ConversationId,
    Guid MessageId,
    string UtilisateurId,
    string Motif,
    string Statut,
    DateTimeOffset CreeLe,
    DateTimeOffset? TraiteLe,
    string? TraitePar,
    string? Decision);

/// <summary>Indicateurs agrégés de l'assistant (administration).</summary>
public sealed record AssistantAdminStats(
    int Conversations,
    int Messages,
    int Messages24h,
    int UtilisateursActifs24h,
    int SignalementsOuverts,
    int ChunksIndex,
    DateTimeOffset? DerniereIndexation,
    string? StatutIndex,
    IReadOnlyList<AssistantUsageFournisseurDto> UsageParFournisseur);

/// <summary>Volume de messages traités par un fournisseur sur 24 h.</summary>
public sealed record AssistantUsageFournisseurDto(
    string Fournisseur,
    int Messages,
    int? JetonsEntree,
    int? JetonsSortie);

/// <summary>Résultat d'une réindexation de l'index assistant.</summary>
public sealed record AssistantReindexResultatDto(
    int Documents,
    int ChunksMisAJour,
    int ChunksSupprimes,
    double DureeSecondes,
    DateTimeOffset Date);
