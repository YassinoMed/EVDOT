namespace MediaLib.Web.Tests;

using System.Security.Claims;
using Bunit;
using MediaLib.Shared.Constants;
using MediaLib.Web.Client;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

/// <summary>
/// E5 — NavMenu (sidebar) : toutes les pages de gestion doivent être accessibles
/// depuis le menu, y compris l'import CSV (/gestion/import) ; les sections
/// protégées ne fuient pas pour un anonyme.
/// </summary>
public sealed class NavMenuTests
{
    [Fact]
    public void SidebarGestionExposeToutesLesRoutesDeGestionYComprisImportCsv()
    {
        using var contexte = CreerContexte(CreerUtilisateur("biblio", Politiques.PeutGererCatalogue, Politiques.EstAdmin));

        var composant = RendreNavMenu(contexte);

        var liens = composant.FindAll("a.nav-link")
            .Select(a => a.GetAttribute("href"))
            .ToArray();
        liens.ShouldContain("/gestion/tableau-de-bord");
        liens.ShouldContain("/gestion/livres");
        liens.ShouldContain("/gestion/inventaire");
        liens.ShouldContain("/gestion/auteurs");
        liens.ShouldContain("/gestion/categories");
        liens.ShouldContain("/gestion/import"); // page ImportCatalogue.razor — ne doit plus manquer
        liens.ShouldContain("/gestion/emprunts");
        liens.ShouldContain("/gestion/avis");
        liens.ShouldContain("/admin/utilisateurs");
        liens.ShouldContain("/admin/audit");
        liens.ShouldContain("/admin/maintenance");
    }

    [Fact]
    public void SidebarAnonymeNaffichePasLesSectionsProtegees()
    {
        using var contexte = CreerContexte(utilisateur: null);

        var composant = RendreNavMenu(contexte);

        var liens = composant.FindAll("a.nav-link")
            .Select(a => a.GetAttribute("href"))
            .ToArray();
        liens.ShouldContain("/");
        liens.ShouldContain("/catalogue");
        liens.ShouldNotContain(l => l != null && l.StartsWith("/gestion/", StringComparison.Ordinal));
        liens.ShouldNotContain(l => l != null && l.StartsWith("/admin/", StringComparison.Ordinal));
        liens.ShouldNotContain(l => l != null && l.StartsWith("/profil", StringComparison.Ordinal));
    }

    private static IRenderedComponent<EnveloppeAuth> RendreNavMenu(BunitContext contexte) =>
        contexte.Render<EnveloppeAuth>(p => p
            .Add(e => e.Etat, Task.FromResult(new AuthenticationState(
                contexte.Services.GetRequiredService<FakeAuthenticationStateProvider>().Utilisateur)))
            .Add(e => e.ChildContent, b =>
            {
                b.OpenComponent<NavMenu>(0);
                b.CloseComponent();
            }));

    private static BunitContext CreerContexte(ClaimsPrincipal? utilisateur)
    {
        var contexte = new BunitContext();
        contexte.JSInterop.Mode = JSRuntimeMode.Loose;
        // bUnit enregistre un IAuthorizationService « placeholder » qui lève une
        // exception ; on le remplace par le vrai service (AddAuthorizationCore ne
        // fait que TryAdd), avec un fournisseur de politiques permissif : le test
        // cible la présence des liens, pas la logique d'autorisation (testée côté API).
        contexte.Services.AddLogging();
        contexte.Services.AddAuthorizationCore();
        contexte.Services.AddSingleton<IAuthorizationService, DefaultAuthorizationService>();
        var fournisseur = new FakeAuthenticationStateProvider(utilisateur);
        contexte.Services.AddSingleton<AuthenticationStateProvider>(fournisseur);
        contexte.Services.AddSingleton<FakeAuthenticationStateProvider>(fournisseur);
        contexte.Services.AddSingleton<IAuthorizationPolicyProvider>(new FakePolicyProvider());
        return contexte;
    }

    private static ClaimsPrincipal CreerUtilisateur(string nom, params string[] politiques)
    {
        var claims = new List<Claim> { new(ClaimTypes.Name, nom) };
        claims.AddRange(politiques.Select(p => new Claim("policy", p)));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));
    }

    /// <summary>Enveloppe fournissant le CascadingValue AuthenticationState exigé par AuthorizeView.</summary>
    private sealed class EnveloppeAuth : ComponentBase
    {
        [Parameter]
        public Task<AuthenticationState>? Etat { get; set; }

        [Parameter]
        public RenderFragment? ChildContent { get; set; }

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<CascadingValue<Task<AuthenticationState>>>(0);
            builder.AddAttribute(1, "Value", Etat);
            builder.AddAttribute(2, "IsFixed", true);
            builder.AddAttribute(3, "ChildContent", ChildContent);
            builder.CloseComponent();
        }
    }

    private sealed class FakeAuthenticationStateProvider(ClaimsPrincipal? utilisateur)
        : AuthenticationStateProvider
    {
        public ClaimsPrincipal Utilisateur { get; } =
            utilisateur ?? new ClaimsPrincipal(new ClaimsIdentity());

        public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
            Task.FromResult(new AuthenticationState(Utilisateur));
    }

    private sealed class FakePolicyProvider : IAuthorizationPolicyProvider
    {
        // Toutes les politiques nommées sont satisfaites : le test cible la
        // présence des liens, pas la logique d'autorisation (testée côté API).
        public Task<AuthorizationPolicy?> GetPolicyAsync(string policyName) =>
            Task.FromResult<AuthorizationPolicy?>(
                new AuthorizationPolicyBuilder()
                    .RequireAuthenticatedUser()
                    .RequireAssertion(_ => true)
                    .Build());

        public Task<AuthorizationPolicy> GetDefaultPolicyAsync() =>
            Task.FromResult(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        public Task<AuthorizationPolicy?> GetFallbackPolicyAsync() =>
            Task.FromResult<AuthorizationPolicy?>(null);
    }
}
