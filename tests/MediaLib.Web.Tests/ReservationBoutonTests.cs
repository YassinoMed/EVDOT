namespace MediaLib.Web.Tests;

using System.Security.Claims;
using Bunit;
using MediaLib.Shared.Dto;
using MediaLib.Web.Client.Api;
using MediaLib.Web.Client.Pages;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

public sealed class ReservationBoutonTests
{
    [Fact]
    public void DetailLivreAfficheLeBoutonReserverMemeSiExemplairesDisponibles()
    {
        using var contexte = CreerContexteAuthentifie();
        var reservations = new FakeReservationsApi();
        contexte.Services.AddSingleton<IReservationsApi>(reservations);
        contexte.Services.AddSingleton<ILivresApi>(new FakeLivresApi());
        contexte.Services.AddSingleton<IEmpruntsApi>(new FakeEmpruntsApi());
        contexte.Services.AddSingleton<IFavorisApi>(new FakeFavorisApi());
        contexte.Services.AddSingleton<IAvisApi>(new FakeAvisApi());

        var auth = contexte.Services.GetRequiredService<AuthenticationStateProvider>();
        var composant = contexte.Render<EnveloppeAuth>(p => p
            .Add(c => c.Etat, auth.GetAuthenticationStateAsync())
            .AddChildContent<DetailLivre>(d => d.Add(x => x.Id, 42)));

        var bouton = composant.FindAll("button")
            .First(b => b.TextContent.Contains("Réserver ce livre", StringComparison.Ordinal));
        bouton.Click();

        reservations.LivresReserves.ShouldBe([42]);
        composant.Markup.ShouldContain("Exemplaire réservé");
    }

    [Fact]
    public void CatalogueAfficheUnBoutonReserverEtCreeLaReservation()
    {
        using var contexte = CreerContexteAuthentifie();
        var reservations = new FakeReservationsApi();
        contexte.Services.AddSingleton<IReservationsApi>(reservations);
        contexte.Services.AddSingleton<ILivresApi>(new FakeLivresApi());
        contexte.Services.AddSingleton<ICategoriesApi>(new FakeCategoriesApi());

        var auth = contexte.Services.GetRequiredService<AuthenticationStateProvider>();
        var composant = contexte.Render<EnveloppeAuth>(p => p
            .Add(c => c.Etat, auth.GetAuthenticationStateAsync())
            .AddChildContent<Catalogue>());

        var bouton = composant.FindAll(".book-card__footer button")
            .First(b => b.TextContent.Contains("Réserver", StringComparison.Ordinal));
        bouton.Click();

        reservations.LivresReserves.ShouldBe([42]);
        composant.Markup.ShouldContain("« Dune » réservé");
    }

    private static BunitContext CreerContexteAuthentifie()
    {
        var contexte = new BunitContext();
        contexte.JSInterop.Mode = JSRuntimeMode.Loose;
        var utilisateur = new ClaimsPrincipal(
            new ClaimsIdentity([new Claim(ClaimTypes.Name, "membre@exemple.test")], "test"));
        contexte.Services.AddLogging();
        contexte.Services.AddAuthorizationCore();
        contexte.Services.AddSingleton<IAuthorizationService, DefaultAuthorizationService>();
        contexte.Services.AddSingleton<IAuthorizationPolicyProvider, FakePolicyProvider>();
        contexte.Services.AddSingleton<AuthenticationStateProvider>(
            new FakeAuthenticationStateProvider(utilisateur));
        return contexte;
    }

    private sealed class FakeReservationsApi : IReservationsApi
    {
        public List<int> LivresReserves { get; } = [];

        public Task<ReservationDto> CreerAsync(int livreId, CancellationToken cancellationToken = default)
        {
            LivresReserves.Add(livreId);
            return Task.FromResult(new ReservationDto(
                1,
                livreId,
                "Dune",
                "Frank Herbert",
                null,
                DateTimeOffset.UtcNow,
                "Disponible",
                1,
                DateTimeOffset.UtcNow.AddDays(3)));
        }

        public Task AnnulerAsync(int id, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task<List<ReservationDto>> MesReservationsAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new List<ReservationDto>());

        public Task<List<ReservationAdminDto>> ListerAsync(bool activesSeulement = false, CancellationToken cancellationToken = default) =>
            Task.FromResult(new List<ReservationAdminDto>());
    }

    private sealed class FakeLivresApi : ILivresApi
    {
        public Task<PagedResult<LivreResume>> RechercherAsync(LivreFiltre filtre, CancellationToken cancellationToken = default) =>
            Task.FromResult(new PagedResult<LivreResume>(
                [new LivreResume(42, "Dune", "9780441172719", "Frank Herbert", "Science-fiction", 1965, 2, 3, null)],
                1,
                1,
                12));

        public Task<LivreDetail?> ObtenirAsync(int id, CancellationToken cancellationToken = default) =>
            Task.FromResult<LivreDetail?>(new LivreDetail(
                id,
                "Dune",
                "9780441172719",
                "Roman de science-fiction.",
                1965,
                3,
                2,
                null,
                1,
                "Frank Herbert",
                1,
                "Science-fiction"));

        public Task CreerAsync(LivreCreer livre, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task ModifierAsync(int id, LivreModifier livre, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task SupprimerAsync(int id, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task TeleverserCouvertureAsync(int id, IBrowserFile fichier, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task SupprimerCouvertureAsync(int id, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<ImportResultatDto> ImporterCatalogueAsync(IBrowserFile fichier, CancellationToken cancellationToken = default) =>
            Task.FromResult(new ImportResultatDto(0, 0, 0, []));
    }

    private sealed class FakeCategoriesApi : ICategoriesApi
    {
        public Task<List<CategorieDto>> ListerAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new List<CategorieDto> { new(1, "Science-fiction") });

        public Task CreerAsync(CategorieCreer categorie, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task ModifierAsync(int id, CategorieCreer categorie, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task SupprimerAsync(int id, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeEmpruntsApi : IEmpruntsApi
    {
        public Task<List<EmpruntDto>> MesEmpruntsAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new List<EmpruntDto>());

        public Task<PagedResult<EmpruntAdminDto>> ListerAsync(bool uniquementEnRetard = false, int page = 1, int taille = 20, CancellationToken cancellationToken = default) =>
            Task.FromResult(new PagedResult<EmpruntAdminDto>([], 0, 1, 20));

        public Task EmprunterAsync(int livreId, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task RetournerAsync(int empruntId, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<EmpruntDto> ProlongerAsync(int empruntId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private sealed class FakeFavorisApi : IFavorisApi
    {
        public Task<List<FavoriDto>> MesFavorisAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new List<FavoriDto>());

        public Task AjouterAsync(int livreId, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task SupprimerAsync(int livreId, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeAvisApi : IAvisApi
    {
        public Task<List<AvisDto>> ParLivreAsync(int livreId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new List<AvisDto>());

        public Task PublierAsync(int livreId, int note, string? commentaire, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task<PagedResult<AvisDto>> RechercherAsync(string? statut, int page, int taille, CancellationToken cancellationToken = default) =>
            Task.FromResult(new PagedResult<AvisDto>([], 0, 1, 20));

        public Task ApprouverAsync(int id, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task RefuserAsync(int id, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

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

    private sealed class FakeAuthenticationStateProvider(ClaimsPrincipal utilisateur)
        : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
            Task.FromResult(new AuthenticationState(utilisateur));
    }

    private sealed class FakePolicyProvider : IAuthorizationPolicyProvider
    {
        public Task<AuthorizationPolicy?> GetPolicyAsync(string policyName) =>
            Task.FromResult<AuthorizationPolicy?>(
                new AuthorizationPolicyBuilder()
                    .RequireAuthenticatedUser()
                    .RequireAssertion(_ => false)
                    .Build());

        public Task<AuthorizationPolicy> GetDefaultPolicyAsync() =>
            Task.FromResult(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        public Task<AuthorizationPolicy?> GetFallbackPolicyAsync() =>
            Task.FromResult<AuthorizationPolicy?>(null);
    }
}
