using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace MediaLib.Web.Client.Api;

public sealed class BffBrowserClient(IJSRuntime jsRuntime, NavigationManager navigation) : IBffBrowserClient, IAsyncDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private IJSObjectReference? _module;

    public async Task<ProfilDto> ConnexionAsync(
        ConnexionRequest demande,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(demande);

        var resultat = await InvokeAsync(
            "connexion",
            JsonSerializer.Serialize(demande, JsonOptions),
            cancellationToken);

        return JsonSerializer.Deserialize<ProfilDto>(resultat.Body, JsonOptions)
            ?? throw new JsonException("Le BFF n'a pas renvoyé de profil.");
    }

    public async Task InscriptionAsync(
        InscriptionRequest demande,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(demande);

        await InvokeAsync(
            "inscription",
            JsonSerializer.Serialize(demande, JsonOptions),
            cancellationToken);
    }

    public async Task DeconnexionAsync(CancellationToken cancellationToken = default)
    {
        await InvokeAsync("deconnexion", null, cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        if (_module is not null)
        {
            await _module.DisposeAsync();
        }
    }

    private async Task<BffBrowserResult> InvokeAsync(
        string operation,
        string? body,
        CancellationToken cancellationToken)
    {
        // Import résolu depuis la racine de l'application : en rendu interactif serveur (Blazor Auto,
        // première visite avant le passage en WASM), un chemin relatif (« ./js/bff.js ») résoudrait
        // contre l'URL de la page courante (ex. /connexion/js/bff.js → 404) et ferait échouer
        // la connexion avec une JSException. BaseUri se termine toujours par « / ».
        _module ??= await jsRuntime.InvokeAsync<IJSObjectReference>(
            "import",
            cancellationToken,
            navigation.ToAbsoluteUri("js/bff.js").ToString());

        // Le module JavaScript renvoie déjà un objet { ok, status, body }.
        // Le lire comme une string provoque une JSException après la réponse HTTP,
        // notamment lors du premier rendu interactif serveur.
        var result = await _module.InvokeAsync<BffBrowserResult>(
            operation,
            cancellationToken,
            body);

        if (!result.Ok)
        {
            throw ApiException.FromPayload(result.Status, result.Body);
        }

        return result;
    }

    private sealed record BffBrowserResult(bool Ok, int Status, string Body);
}
