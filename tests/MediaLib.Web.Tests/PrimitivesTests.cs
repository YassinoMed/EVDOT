namespace MediaLib.Web.Tests;

using System.Net;
using System.Security.Claims;
using Bunit;
using MediaLib.Shared.Dto;
using MediaLib.Web.Client.Api;
using MediaLib.Web.Client.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

/// <summary>
/// G3 — bUnit des primitives accessibles : Pagination (aria-current, masquage),
/// ThemeToggle (bascule ARIA), Skeleton (décoration non exposée),
/// NotificationBell (libellé dynamique), UserMenu (secours anonyme).
/// </summary>
public sealed class PrimitivesTests
{
    [Fact]
    public void PaginationMasqueeQuandUneSeulePage()
    {
        using var contexte = new BunitContext();

        var composant = contexte.Render<Pagination>(parametres => parametres
            .Add(p => p.Page, 1)
            .Add(p => p.Taille, 20)
            .Add(p => p.Total, 5));

        composant.Markup.ShouldNotContain("pagination");
    }

    [Fact]
    public void PaginationExposeLeRoleEtLaPageCouranteAvecAriaCurrent()
    {
        using var contexte = new BunitContext();

        var composant = contexte.Render<Pagination>(parametres => parametres
            .Add(p => p.Page, 2)
            .Add(p => p.Taille, 10)
            .Add(p => p.Total, 35));

        composant.Markup.ShouldContain("aria-label=\"Pagination\"");
        composant.Find(".page-link.active").GetAttribute("aria-current").ShouldBe("page");
        composant.FindAll(".page-link").Count.ShouldBe(4);
        composant.Markup.ShouldContain("aria-label=\"Page 3\"");
    }

    [Fact]
    public void PaginationDeclencheLeChangementDePage()
    {
        using var contexte = new BunitContext();
        var pageRecue = 0;

        var composant = contexte.Render<Pagination>(parametres => parametres
            .Add(p => p.Page, 1)
            .Add(p => p.Taille, 10)
            .Add(p => p.Total, 30)
            .Add(p => p.OnPageChanged, valeur => pageRecue = valeur));

        composant.Find("a[aria-label='Page 3']").Click();

        pageRecue.ShouldBe(3);
    }

    [Fact]
    public void ThemeToggleExposeUnBoutonBasculeAvecLibelle()
    {
        using var contexte = new BunitContext();
        contexte.JSInterop.Mode = JSRuntimeMode.Loose;

        var composant = contexte.Render<ThemeToggle>();

        var bouton = composant.Find("button.theme-toggle");
        bouton.GetAttribute("aria-pressed").ShouldBe("false");
        bouton.GetAttribute("aria-label").ShouldBe("Passer en thème sombre");

        bouton.Click();

        composant.Find("button.theme-toggle").GetAttribute("aria-pressed").ShouldBe("true");
        composant.Find("button.theme-toggle").GetAttribute("aria-label").ShouldBe("Repasser en thème clair");
    }

    [Fact]
    public void SkeletonRendDeuxBarresParBlocEtResteDecoratif()
    {
        using var contexte = new BunitContext();

        var composant = contexte.Render<Skeleton>(parametres => parametres.Add(p => p.Count, 2));

        composant.FindAll(".skeleton").Count.ShouldBe(4);
        composant.Markup.ShouldNotContain("aria-live");
    }

    [Fact]
    public void ConfirmationModalEscapeDeclencheLAnnulation()
    {
        using var contexte = new BunitContext();
        contexte.JSInterop.Mode = JSRuntimeMode.Loose;
        var annule = false;
        var confirme = false;

        var composant = contexte.Render<ConfirmationModal>(parametres => parametres
            .Add(p => p.IsOpen, true)
            .Add(p => p.Title, "Supprimer ?")
            .Add(p => p.OnConfirm, () => confirme = true)
            .Add(p => p.OnCancel, () => annule = true));

        composant.Find(".modal").KeyDown("Escape");

        annule.ShouldBeTrue();
        confirme.ShouldBeFalse();
    }

    [Fact]
    public void ConfirmationModalPiegeLaTabulationSansFermer()
    {
        using var contexte = new BunitContext();
        contexte.JSInterop.Mode = JSRuntimeMode.Loose;
        var annule = false;
        var confirme = false;

        var composant = contexte.Render<ConfirmationModal>(parametres => parametres
            .Add(p => p.IsOpen, true)
            .Add(p => p.Title, "Supprimer ?")
            .Add(p => p.OnConfirm, () => confirme = true)
            .Add(p => p.OnCancel, () => annule = true));

        // Tab / Shift+Tab cyclent le focus (piège) : le dialogue reste ouvert.
        composant.Find(".modal").KeyDown(new Microsoft.AspNetCore.Components.Web.KeyboardEventArgs
        {
            Key = "Tab",
            ShiftKey = true,
        });
        composant.Find(".modal").KeyDown("Tab");

        annule.ShouldBeFalse();
        confirme.ShouldBeFalse();
        composant.Find(".modal").ShouldNotBeNull();
    }

    [Fact]
    public void ClocheNotificationsExposeLeNombreDeNonLues()
    {
        using var contexte = new BunitContext();
        contexte.JSInterop.Mode = JSRuntimeMode.Loose;
        contexte.AddAuthorization().SetAuthorized("Membre Test");
        contexte.Services.AddSingleton<FakeNotificationsApi>(new FakeNotificationsApi(nonLues: 3));
        contexte.Services.AddScoped<INotificationsApi>(services => services.GetRequiredService<FakeNotificationsApi>());

        var composant = contexte.Render<CascadingAuthenticationState>(parametres => parametres
            .AddChildContent<NotificationBell>());

        var lien = composant.Find("a.notification-bell");
        lien.GetAttribute("aria-label").ShouldBe("Notifications : 3 non lue(s)");
        composant.Markup.ShouldContain("notification-bell__badge");
    }

    [Fact]
    public void MenuUtilisateurAnonymeProposeConnexionEtInscription()
    {
        using var contexte = new BunitContext();
        contexte.JSInterop.Mode = JSRuntimeMode.Loose;
        contexte.AddAuthorization().SetNotAuthorized();
        contexte.Services.AddSingleton<IBffBrowserClient, FakeBffBrowserClient>();

        var composant = contexte.Render<CascadingAuthenticationState>(parametres => parametres
            .AddChildContent<UserMenu>());

        composant.Markup.ShouldContain("Connexion");
        composant.Markup.ShouldContain("Créer un compte");
        composant.Markup.ShouldNotContain("Se déconnecter");
    }

    [Fact]
    public void MenuUtilisateurAuthentifieAfficheIdentiteEtDeconnexion()
    {
        using var contexte = new BunitContext();
        contexte.JSInterop.Mode = JSRuntimeMode.Loose;
        contexte.AddAuthorization()
            .SetAuthorized("Camille Test")
            .SetClaims(new Claim(ClaimTypes.Email, "camille@medialib.local"));
        contexte.Services.AddSingleton<IBffBrowserClient, FakeBffBrowserClient>();

        var composant = contexte.Render<CascadingAuthenticationState>(parametres => parametres
            .AddChildContent<UserMenu>());

        composant.Markup.ShouldContain("Camille Test");
        composant.Markup.ShouldContain("camille@medialib.local");
        composant.Markup.ShouldContain("Se déconnecter");
    }

    private sealed class FakeNotificationsApi(int nonLues) : INotificationsApi
    {
        public Task<NotificationCompteDto> CompterAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new NotificationCompteDto(nonLues, nonLues + 2));

        public Task<List<NotificationDto>> MesNotificationsAsync(bool nonLuesSeulement = false, int limite = 50, CancellationToken cancellationToken = default) =>
            Task.FromResult(new List<NotificationDto>());

        public Task MarquerLueAsync(int id, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task MarquerToutesLuesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeBffBrowserClient : IBffBrowserClient
    {
        public Task<ProfilDto> ConnexionAsync(ConnexionRequest demande, CancellationToken cancellationToken = default) =>
            throw new System.NotImplementedException();

        public Task InscriptionAsync(InscriptionRequest demande, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task DeconnexionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task<ProfilDto> ProfilAsync(CancellationToken cancellationToken = default) =>
            throw new System.NotImplementedException();
    }
}
