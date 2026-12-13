namespace MediaLib.Application.Ports;

using MediaLib.Domain.Entities;
using MediaLib.Shared.Dto;

/// <summary>Persistance des signalements d'assistant (métadonnées uniquement, jamais le contenu).</summary>
public interface IAssistantReportStore
{
    Task AjouterAsync(AssistantReport signalement, CancellationToken ct = default);

    Task<AssistantReport?> TrouverAsync(Guid id, CancellationToken ct = default);

    Task EnregistrerAsync(CancellationToken ct = default);

    /// <summary>Liste paginée ; <paramref name="statut"/> : null, "ouvert", "traite" ou "rejete".</summary>
    Task<PagedResult<AssistantSignalementDto>> ListerAsync(string? statut, int page, int taille, CancellationToken ct = default);

    Task<int> CompterOuvertsAsync(CancellationToken ct = default);
}
