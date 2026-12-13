namespace MediaLib.Infrastructure.Assistant;

using System.Diagnostics;
using MediaLib.Application.Assistant;
using MediaLib.Application.Exceptions;
using MediaLib.Application.Ports;
using Microsoft.Extensions.Options;

/// <summary>Embeddings via l'API Gemini (batchEmbedContents). Textes publics uniquement.</summary>
public sealed class GeminiEmbeddingProvider(IHttpClientFactory factory, IOptions<AssistantOptions> optionsAccessor)
    : IEmbeddingProvider
{
    private const int TailleLot = 25;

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
        if (string.IsNullOrWhiteSpace(options.GeminiApiKey))
        {
            throw new AssistantProviderException("Fournisseur d'embedding non configuré.");
        }

        var client = factory.CreateClient("AssistantGemini");
        var taskType = usage == EmbeddingUsage.Document ? "RETRIEVAL_DOCUMENT" : "RETRIEVAL_QUERY";
        var resultats = new List<float[]>(textes.Count);
        var usageLabel = usage == EmbeddingUsage.Document ? "document" : "requete";

        foreach (var lot in textes.Chunk(TailleLot))
        {
            var debut = Stopwatch.GetTimestamp();
            var payload = new
            {
                requests = lot
                    .Select(t => new
                    {
                        model = $"models/{options.GeminiModeleEmbedding}",
                        content = new { parts = new[] { new { text = t } } },
                        taskType,
                    })
                    .ToArray(),
            };

            using var reponse = await AssistantHttp
                .PostJsonAsync(
                    client,
                    $"models/{options.GeminiModeleEmbedding}:batchEmbedContents",
                    payload,
                    new Dictionary<string, string> { ["x-goog-api-key"] = options.GeminiApiKey },
                    ct)
                .ConfigureAwait(false);

            if (!reponse.IsSuccessStatusCode)
            {
                throw new AssistantProviderException(
                    $"L'embedding a été refusé par le fournisseur ({(int)reponse.StatusCode}).");
            }

            var corps = await AssistantHttp
                .LireAsync<GeminiBatchResponse>(reponse, ct)
                .ConfigureAwait(false);
            if (corps.Embeddings is null || corps.Embeddings.Count != lot.Length)
            {
                throw new AssistantProviderException("Le fournisseur d'embedding a retourné un lot incomplet.");
            }

            resultats.AddRange(corps.Embeddings.Select(e => e.Values ?? []));
            AssistantMetrics.EnregistrerEmbeddings(
                lot.Length, usageLabel, Stopwatch.GetElapsedTime(debut).TotalSeconds);
        }

        return resultats;
    }

    private sealed record GeminiBatchResponse(IReadOnlyList<GeminiEmbedding>? Embeddings);

    private sealed record GeminiEmbedding(float[]? Values);
}
