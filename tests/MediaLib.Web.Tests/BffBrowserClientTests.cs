namespace MediaLib.Web.Tests;

using System.Reflection;
using System.Text.Json;
using MediaLib.Shared.Dto;
using MediaLib.Web.Client.Api;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Shouldly;
using Xunit;

public sealed class BffBrowserClientTests
{
    [Fact]
    public async Task ConnexionAsyncAccepteDirectementLobjetRetourneParLeModule()
    {
        var profil = new ProfilDto(
            "membre-1",
            "membre@example.test",
            "Membre",
            "Test",
            "Membre",
            Actif: true);
        var module = new FakeModule(profil);
        var runtime = new FakeRuntime(module);
        var navigation = new FakeNavigationManager();
        await using var client = new BffBrowserClient(runtime, navigation);

        var resultat = await client.ConnexionAsync(new ConnexionRequest
        {
            Email = profil.Email,
            MotDePasse = "test-only",
        });

        resultat.ShouldBe(profil);
        module.Operation.ShouldBe("connexion");
        runtime.ImportedUri.ShouldBe("https://localhost:5181/js/bff.js");
    }

    private sealed class FakeRuntime(IJSObjectReference module) : IJSRuntime
    {
        public string? ImportedUri { get; private set; }

        public ValueTask<T> InvokeAsync<T>(string identifier, params object?[]? args) =>
            InvokeAsync<T>(identifier, CancellationToken.None, args);

        public ValueTask<T> InvokeAsync<T>(
            string identifier,
            CancellationToken cancellationToken,
            params object?[]? args)
        {
            if (identifier != "import")
            {
                throw new JSException($"Opération JS inattendue : {identifier}");
            }

            ImportedUri = args?[0]?.ToString();
            return new ValueTask<T>((T)module);
        }
    }

    private sealed class FakeModule(ProfilDto profil) : IJSObjectReference
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        public string? Operation { get; private set; }

        public ValueTask<T> InvokeAsync<T>(string identifier, params object?[]? args) =>
            InvokeAsync<T>(identifier, CancellationToken.None, args);

        public ValueTask<T> InvokeAsync<T>(
            string identifier,
            CancellationToken cancellationToken,
            params object?[]? args)
        {
            Operation = identifier;
            if (typeof(T) == typeof(string))
            {
                throw new JSException("Le module renvoie un objet, pas une chaîne JSON.");
            }

            var resultatType = typeof(BffBrowserClient).GetNestedType(
                "BffBrowserResult",
                BindingFlags.NonPublic)!;
            var body = JsonSerializer.Serialize(profil, JsonOptions);
            var resultat = Activator.CreateInstance(resultatType, [true, 200, body])!;
            return new ValueTask<T>((T)resultat);
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class FakeNavigationManager : NavigationManager
    {
        public FakeNavigationManager() => Initialize(
            "https://localhost:5181/",
            "https://localhost:5181/connexion");
    }
}
