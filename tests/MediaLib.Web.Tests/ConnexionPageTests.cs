namespace MediaLib.Web.Tests;

using Bunit;
using MediaLib.Shared.Dto;
using MediaLib.Web.Client.Api;
using MediaLib.Web.Client.Pages;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

/// <summary>
/// E5 — page /connexion : le paramètre query inscription=1 (émis par la page
/// d'inscription) ne doit pas lever d'exception et doit afficher le bandeau de succès.
/// Un bool [SupplyParameterFromQuery] n'accepte que true/false : le paramètre est
/// reçu en string? et interprété de façon tolérante.
/// </summary>
public sealed class ConnexionPageTests
{
    [Fact]
    public void Inscription1AfficheLeBandeauDeSucces()
    {
        var markup = RendreMarkupConnexion("1");

        markup.ShouldContain("Votre compte a été créé");
    }

    [Fact]
    public void InscriptionTrueAfficheLeBandeauDeSucces()
    {
        var markup = RendreMarkupConnexion("true");

        markup.ShouldContain("Votre compte a été créé");
    }

    [Fact]
    public void SansParametreInscriptionLeBandeauResteCache()
    {
        var markup = RendreMarkupConnexion(null);

        markup.ShouldNotContain("Votre compte a été créé");
    }

    private static string RendreMarkupConnexion(string? inscription)
    {
        using var contexte = new BunitContext();
        contexte.JSInterop.Mode = JSRuntimeMode.Loose;
        contexte.Services.AddSingleton<IBffBrowserClient, FakeBffBrowserClient>();

        // bUnit exige de passer les [SupplyParameterFromQuery] par une navigation réelle :
        // on reproduit ainsi le chemin exact de l'URL /connexion?inscription=1.
        var navigation = contexte.Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo(inscription is null ? "/connexion" : $"/connexion?inscription={inscription}");

        var composant = contexte.Render<Connexion>();

        return composant.Markup;
    }

    private sealed class FakeBffBrowserClient : IBffBrowserClient
    {
        public Task<ProfilDto> ConnexionAsync(ConnexionRequest demande, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task InscriptionAsync(InscriptionRequest demande, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task DeconnexionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
