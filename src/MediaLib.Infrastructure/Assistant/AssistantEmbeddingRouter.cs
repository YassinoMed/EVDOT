namespace MediaLib.Infrastructure.Assistant;

using MediaLib.Application.Assistant;
using MediaLib.Application.Exceptions;
using MediaLib.Application.Ports;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Routage des embeddings : Gemini primaire, NVIDIA NIM de secours (ADR 0017).
/// Toute panne transitoire, de quota ou de configuration du primaire déclenche le secours ;
/// si les deux échouent, l'appelant reçoit AssistantUnavailableException (HTTP 503).
/// </summary>
public sealed class AssistantEmbeddingRouter(
    [FromKeyedServices("gemini")] IEmbeddingProvider primaire,
    [FromKeyedServices("nvidia")] IEmbeddingProvider secours) : IEmbeddingProvider
{
    public async Task<IReadOnlyList<float[]>> GenererAsync(
        IReadOnlyList<string> textes,
        EmbeddingUsage usage,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(textes);

        try
        {
            return await primaire.GenererAsync(textes, usage, ct).ConfigureAwait(false);
        }
        catch (AssistantProviderException)
        {
            // Le secours est tenté ci-dessous.
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            // Délai du primaire dépassé : le secours est tenté ci-dessous.
        }

        try
        {
            return await secours.GenererAsync(textes, usage, ct).ConfigureAwait(false);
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
