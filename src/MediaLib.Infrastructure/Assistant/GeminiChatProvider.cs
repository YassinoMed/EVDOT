namespace MediaLib.Infrastructure.Assistant;

using System.Diagnostics;
using System.Text;
using MediaLib.Application.Assistant;
using MediaLib.Application.Exceptions;
using MediaLib.Application.Ports;
using Microsoft.Extensions.Options;

/// <summary>Fournisseur de génération primaire : API Gemini (generateContent).</summary>
public sealed class GeminiChatProvider(IHttpClientFactory factory, IOptions<AssistantOptions> optionsAccessor)
    : IChatCompletionProvider
{
    public async Task<ChatCompletionResponse> CompleterAsync(ChatCompletionRequest requete, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(requete);

        var options = optionsAccessor.Value;
        if (string.IsNullOrWhiteSpace(options.GeminiApiKey))
        {
            throw new AssistantProviderException("Fournisseur de génération Gemini non configuré.");
        }

        var systeme = requete.Messages.FirstOrDefault(m => string.Equals(m.Role, "system", StringComparison.Ordinal));
        var contents = requete.Messages
            .Where(m => !string.Equals(m.Role, "system", StringComparison.Ordinal))
            .Select(m => new
            {
                role = string.Equals(m.Role, "assistant", StringComparison.Ordinal) ? "model" : "user",
                parts = new[] { new { text = m.Contenu } },
            })
            .ToArray();

        var payload = new
        {
            systemInstruction = systeme is null
                ? null
                : new { parts = new[] { new { text = systeme.Contenu } } },
            contents,
            generationConfig = new
            {
                temperature = requete.Temperature,
                maxOutputTokens = requete.JetonsMax,
                candidateCount = 1,
            },
        };

        var client = factory.CreateClient("AssistantGemini");
        var debut = Stopwatch.GetTimestamp();
        using var reponse = await AssistantHttp
            .PostJsonAsync(
                client,
                $"models/{options.GeminiModeleChat}:generateContent",
                payload,
                new Dictionary<string, string> { ["x-goog-api-key"] = options.GeminiApiKey },
                ct)
            .ConfigureAwait(false);

        if (!reponse.IsSuccessStatusCode)
        {
            throw new AssistantProviderException(
                $"La génération a été refusée par Gemini ({(int)reponse.StatusCode}).");
        }

        var corps = await AssistantHttp.LireAsync<GeminiChatResponse>(reponse, ct).ConfigureAwait(false);
        var candidat = corps.Candidates is { Count: > 0 } ? corps.Candidates[0] : null;
        var texte = candidat?.Content?.Parts is { Count: > 0 }
            ? string.Concat(candidat.Content.Parts.Select(p => p.Text))
            : string.Empty;
        if (string.IsNullOrWhiteSpace(texte))
        {
            throw new AssistantProviderException("Gemini a renvoyé une réponse vide ou bloquée.");
        }

        AssistantMetrics.EnregistrerGeneration(
            "gemini", Stopwatch.GetElapsedTime(debut).TotalSeconds);

        return new ChatCompletionResponse(
            texte,
            "gemini",
            options.GeminiModeleChat,
            corps.Usage?.PromptTokenCount,
            corps.Usage?.CandidatesTokenCount);
    }

    private sealed record GeminiChatResponse(
        IReadOnlyList<GeminiCandidat>? Candidates,
        GeminiUsage? Usage);

    private sealed record GeminiCandidat(GeminiContenu? Content);

    private sealed record GeminiContenu(IReadOnlyList<GeminiPart> Parts);

    private sealed record GeminiPart(string? Text);

    private sealed record GeminiUsage(int? PromptTokenCount, int? CandidatesTokenCount);
}
