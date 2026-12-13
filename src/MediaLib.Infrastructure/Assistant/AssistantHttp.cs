namespace MediaLib.Infrastructure.Assistant;

using System.Net.Http.Json;
using System.Text.Json;
using MediaLib.Application.Exceptions;

/// <summary>
/// Appels HTTP vers les fournisseurs d'IA : JSON camelCase, une seule relance
/// sur erreur transitoire (429/5xx/réseau), délai global porté par le HttpClient.
/// Aucune clé API n'est jamais incluse dans les messages d'exception.
/// </summary>
internal static class AssistantHttp
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static async Task<HttpResponseMessage> PostJsonAsync(
        HttpClient client,
        string chemin,
        object payload,
        IReadOnlyDictionary<string, string>? enTetes,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(client);
        for (var tentative = 0; ; tentative++)
        {
            using var requete = new HttpRequestMessage(HttpMethod.Post, chemin)
            {
                Content = JsonContent.Create(payload, options: Json),
            };
            if (enTetes is not null)
            {
                foreach (var (nom, valeur) in enTetes)
                {
                    requete.Headers.TryAddWithoutValidation(nom, valeur);
                }
            }

            HttpResponseMessage reponse;
            try
            {
                reponse = await client
                    .SendAsync(requete, HttpCompletionOption.ResponseHeadersRead, ct)
                    .ConfigureAwait(false);
            }
            catch (TaskCanceledException) when (!ct.IsCancellationRequested)
            {
                throw new AssistantProviderException("Le fournisseur n'a pas répondu dans le délai imparti.");
            }
            catch (HttpRequestException exception)
            {
                if (tentative == 0)
                {
                    await Task.Delay(500, ct).ConfigureAwait(false);
                    continue;
                }

                throw new AssistantProviderException("Le fournisseur est injoignable.", exception);
            }

            if ((int)reponse.StatusCode == 429 || (int)reponse.StatusCode >= 500)
            {
                if (tentative == 0)
                {
                    reponse.Dispose();
                    await Task.Delay(800, ct).ConfigureAwait(false);
                    continue;
                }

                reponse.Dispose();
                throw new AssistantProviderException($"Le fournisseur a répondu {(int)reponse.StatusCode}.");
            }

            return reponse;
        }
    }

    public static async Task<T> LireAsync<T>(HttpResponseMessage reponse, CancellationToken ct)
    {
        try
        {
            return await reponse.Content
                .ReadFromJsonAsync<T>(Json, ct)
                .ConfigureAwait(false)
                ?? throw new AssistantProviderException("Réponse du fournisseur vide ou illisible.");
        }
        catch (JsonException exception)
        {
            throw new AssistantProviderException("Réponse du fournisseur illisible.", exception);
        }
    }
}
