using System.Text.Json;
using Microsoft.JSInterop;

namespace MediaLib.Web.Client.Api;

public sealed class BffBrowserClient(IJSRuntime jsRuntime) : IBffBrowserClient, IAsyncDisposable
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
        _module ??= await jsRuntime.InvokeAsync<IJSObjectReference>(
            "import",
            cancellationToken,
            "./js/bff.js");

        var json = await _module.InvokeAsync<string>(
            operation,
            cancellationToken,
            body);

        var result = JsonSerializer.Deserialize<BffBrowserResult>(json, JsonOptions)
            ?? throw new JsonException("Réponse BFF invalide.");

        if (!result.Ok)
        {
            throw ApiException.FromPayload(result.Status, result.Body);
        }

        return result;
    }

    private sealed record BffBrowserResult(bool Ok, int Status, string Body);
}
