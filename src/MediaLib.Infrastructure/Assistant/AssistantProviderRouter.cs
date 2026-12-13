namespace MediaLib.Infrastructure.Assistant;

using MediaLib.Application.Exceptions;
using MediaLib.Application.Ports;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Routage hybride : Gemini primaire, NVIDIA de secours. Toute panne transitoire,
/// de quota ou de configuration du primaire déclenche le secours ; si les deux
/// échouent, l'appelant reçoit AssistantUnavailableException (HTTP 503).
/// </summary>
public sealed class AssistantProviderRouter(
    [FromKeyedServices("gemini")] IChatCompletionProvider primaire,
    [FromKeyedServices("nvidia")] IChatCompletionProvider secours) : IChatCompletionProvider
{
    public async Task<ChatCompletionResponse> CompleterAsync(ChatCompletionRequest requete, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(requete);

        try
        {
            return await primaire.CompleterAsync(requete, ct).ConfigureAwait(false);
        }
        catch (AssistantProviderException)
        {
            AssistantMetrics.EnregistrerSecours("gemini");
            // Le secours est tenté ci-dessous.
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            // Délai du primaire dépassé : le secours est tenté ci-dessous.
        }

        try
        {
            return await secours.CompleterAsync(requete, ct).ConfigureAwait(false);
        }
        catch (AssistantProviderException exception)
        {
            throw new AssistantUnavailableException(exception);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new AssistantUnavailableException();
        }
    }
}
