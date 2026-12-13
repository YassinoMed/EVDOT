namespace MediaLib.Application.Services;

using MediaLib.Application.Ports;
using MediaLib.Domain;
using MediaLib.Domain.Entities;
using MediaLib.Shared.Dto;

/// <summary>
/// Administration de l'assistant : uniquement des métriques agrégées et des
/// signalements métadonnés. Jamais le contenu des conversations.
/// </summary>
public sealed class AdminAssistantService(
    IAssistantMetricsStore metriques,
    IAssistantIndexStore index,
    IAssistantReportStore signalements,
    IAssistantIndexer indexeur,
    IAuditWriter audit,
    IClock horloge) : IAdminAssistantService
{
    public async Task<AssistantAdminStats> StatistiquesAsync(CancellationToken ct = default)
    {
        var maintenant = horloge.UtcNow;
        var (derniereIndexation, nombreChunks, statutIndex) = await index.EtatAsync(ct).ConfigureAwait(false);
        var usage = await metriques
            .UsageParFournisseurAsync(maintenant.AddDays(-1), ct)
            .ConfigureAwait(false);

        return new AssistantAdminStats(
            await metriques.CompterConversationsAsync(ct).ConfigureAwait(false),
            await metriques.CompterMessagesAsync(null, ct).ConfigureAwait(false),
            await metriques.CompterMessagesAsync(maintenant.AddDays(-1), ct).ConfigureAwait(false),
            await metriques.CompterUtilisateursActifsAsync(maintenant.AddDays(-1), ct).ConfigureAwait(false),
            await signalements.CompterOuvertsAsync(ct).ConfigureAwait(false),
            nombreChunks,
            derniereIndexation,
            statutIndex,
            usage
                .Select(u => new AssistantUsageFournisseurDto(u.Fournisseur, u.Messages, u.JetonsEntree, u.JetonsSortie))
                .ToList());
    }

    public async Task<Resultat<PagedResult<AssistantSignalementDto>>> SignalementsAsync(
        string? statut,
        int page,
        int taille,
        CancellationToken ct = default)
    {
        if (page < 1 || taille is < 1 or > 100)
        {
            return ErreursMetier.ParametreInvalide;
        }

        var statutNormalise = statut?.Trim().ToLowerInvariant() switch
        {
            "ouvert" => "ouvert",
            "traite" => "traite",
            "rejete" => "rejete",
            null or "" => null,
            _ => "invalide",
        };
        if (statutNormalise == "invalide")
        {
            return ErreursMetier.ParametreInvalide;
        }

        return Resultat<PagedResult<AssistantSignalementDto>>.Succes(
            await signalements.ListerAsync(statutNormalise, page, taille, ct).ConfigureAwait(false));
    }

    public async Task<Resultat<bool>> TraiterSignalementAsync(
        string adminId,
        Guid id,
        TraiterSignalementRequest demande,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(demande);

        var signalement = await signalements.TrouverAsync(id, ct).ConfigureAwait(false);
        if (signalement is null)
        {
            return ErreursMetier.AssistantSignalementIntrouvable;
        }

        var statut = demande.Decision == "traite"
            ? StatutSignalementAssistant.Traite
            : StatutSignalementAssistant.Rejete;
        var resultat = signalement.Traiter(adminId, demande.Commentaire ?? demande.Decision, statut, horloge.UtcNow);
        if (!resultat.EstSucces)
        {
            return Resultat<bool>.Echec(resultat.Erreur!);
        }

        await signalements.EnregistrerAsync(ct).ConfigureAwait(false);
        await audit
            .EnregistrerAsync(
                adminId,
                "assistant-signalement-traite",
                "AssistantReport",
                id.ToString(),
                demande.Decision,
                null,
                ct)
            .ConfigureAwait(false);
        return Resultat<bool>.Succes(true);
    }

    public async Task<Resultat<AssistantReindexResultat>> ReindexerAsync(CancellationToken ct = default)
    {
        var resultat = await indexeur.ReindexerAsync(ct).ConfigureAwait(false);
        await audit
            .EnregistrerAsync(
                null,
                "assistant-reindexation",
                "AssistantIndex",
                null,
                $"{resultat.ChunksMisAJour} fragments",
                null,
                ct)
            .ConfigureAwait(false);
        return Resultat<AssistantReindexResultat>.Succes(resultat);
    }
}
