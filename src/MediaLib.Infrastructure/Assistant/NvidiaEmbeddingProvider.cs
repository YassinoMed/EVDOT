namespace MediaLib.Infrastructure.Assistant;

using MediaLib.Application.Assistant;
using MediaLib.Application.Exceptions;
using MediaLib.Application.Ports;
using Microsoft.Extensions.Options;

/// <summary>
/// Fournisseur d'embeddings de secours : NVIDIA NIM (API compatible OpenAI, endpoint
/// « embeddings »). Textes publics uniquement (catalogue), jamais de données personnelles.
/// </summary>
public sealed class NvidiaEmbeddingProvider(IHttpClientFactory factory, IOptions<AssistantOptions> optionsAccessor)
    : IEmbeddingProvider
{
    public async Task<IReadOnlyList<float[]>> GenererAsync(
        IReadOnlyList<string> textes,
        EmbeddingUsage usage,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(textes);
        if (textes.Count == 0)
        {
            return [];
        }

        var options = optionsAccessor.Value;
        if (string.IsNullOrWhiteSpace(options.NvidiaApiKey))
        {
            throw new AssistantProviderException("Fournisseur d'embedding NVIDIA non configuré.");
        }

        var payload = new
        {
            model = options.NvidiaModeleEmbedding,
            input = textes,
            // « passage » pour les documents indexés, « query » pour la question de l'utilisateur.
            input_type = usage == EmbeddingUsage.Document ? "passage" : "query",
        };

        var client = factory.CreateClient("AssistantNvidia");
        using var reponse = await AssistantHttp
            .PostJsonAsync(
                client,
                "embeddings",
                payload,
                new Dictionary<string, string> { ["Authorization"] = $"Bearer {options.NvidiaApiKey}" },
                ct)
            .ConfigureAwait(false);

        if (!reponse.IsSuccessStatusCode)
        {
            throw new AssistantProviderException(
                $"L'embedding a été refusé par NVIDIA ({(int)reponse.StatusCode}).");
        }

        var corps = await AssistantHttp.LireAsync<OpenAiEmbeddingsResponse>(reponse, ct).ConfigureAwait(false);
        if (corps.Data is null || corps.Data.Count != textes.Count)
        {
            throw new AssistantProviderException("NVIDIA a retourné un lot d'embeddings incomplet.");
        }

        // Réordonne selon l'index renvoyé par l'API pour garantir l'alignement texte ↔ vecteur.
        return corps.Data
            .OrderBy(d => d.Index)
            .Select(d => d.Embedding ?? [])
            .ToList();
    }

    private sealed record OpenAiEmbeddingsResponse(IReadOnlyList<OpenAiEmbedding>? Data);

    private sealed record OpenAiEmbedding(int Index, float[]? Embedding);
}
