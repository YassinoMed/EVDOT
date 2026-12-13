namespace MediaLib.Infrastructure.Assistant;

using System.Diagnostics;
using System.Text.Json.Serialization;
using MediaLib.Application.Assistant;
using MediaLib.Application.Exceptions;
using MediaLib.Application.Ports;
using Microsoft.Extensions.Options;

/// <summary>Fournisseur de génération de secours : NVIDIA NIM (API compatible OpenAI).</summary>
public sealed class NvidiaChatProvider(IHttpClientFactory factory, IOptions<AssistantOptions> optionsAccessor)
    : IChatCompletionProvider
{
    public async Task<ChatCompletionResponse> CompleterAsync(ChatCompletionRequest requete, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(requete);

        var options = optionsAccessor.Value;
        if (string.IsNullOrWhiteSpace(options.NvidiaApiKey))
        {
            throw new AssistantProviderException("Fournisseur de génération NVIDIA non configuré.");
        }

        var payload = new
        {
            model = options.NvidiaModeleChat,
            messages = requete.Messages
                .Select(m => new { role = m.Role, content = m.Contenu })
                .ToArray(),
            temperature = requete.Temperature,
            max_tokens = requete.JetonsMax,
            stream = false,
            // Les modèles NIM récents sont des modèles de raisonnement : sans ce flag,
            // la réponse arrive dans « reasoning_content » et « content » est null.
            chat_template_kwargs = new { enable_thinking = false },
        };

        var client = factory.CreateClient("AssistantNvidia");
        var debut = Stopwatch.GetTimestamp();
        using var reponse = await AssistantHttp
            .PostJsonAsync(
                client,
                "chat/completions",
                payload,
                new Dictionary<string, string> { ["Authorization"] = $"Bearer {options.NvidiaApiKey}" },
                ct)
            .ConfigureAwait(false);

        if (!reponse.IsSuccessStatusCode)
        {
            throw new AssistantProviderException(
                $"La génération a été refusée par NVIDIA ({(int)reponse.StatusCode}).");
        }

        var corps = await AssistantHttp.LireAsync<OpenAiChatResponse>(reponse, ct).ConfigureAwait(false);
        var message = corps.Choices is { Count: > 0 } ? corps.Choices[0].Message : null;
        // Repli sur « reasoning_content » si un modèle renvoie malgré tout son texte en mode raisonnement.
        var texte = message?.Content;
        if (string.IsNullOrWhiteSpace(texte))
        {
            texte = message?.ReasoningContent;
        }

        if (string.IsNullOrWhiteSpace(texte))
        {
            throw new AssistantProviderException("NVIDIA a renvoyé une réponse vide.");
        }

        AssistantMetrics.EnregistrerGeneration(
            "nvidia", Stopwatch.GetElapsedTime(debut).TotalSeconds);

        return new ChatCompletionResponse(
            texte,
            "nvidia",
            options.NvidiaModeleChat,
            corps.Usage?.PromptTokens,
            corps.Usage?.CompletionTokens);
    }

    private sealed record OpenAiChatResponse(IReadOnlyList<OpenAiChoix>? Choices, OpenAiUsage? Usage);

    private sealed record OpenAiChoix(OpenAiMessage? Message);

    private sealed record OpenAiMessage(
        string? Content,
        [property: JsonPropertyName("reasoning_content")] string? ReasoningContent);

    private sealed record OpenAiUsage(int? PromptTokens, int? CompletionTokens);
}
