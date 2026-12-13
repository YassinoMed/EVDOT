namespace MediaLib.Web.Tests;

using System.Reflection;
using Bunit;
using MediaLib.Shared.Constants;
using MediaLib.Shared.Dto;
using MediaLib.Web.Client.Api;
using MediaLib.Web.Client.Pages;
using MediaLib.Web.Client.Pages.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

public sealed class AssistantPagesTests
{
    [Fact]
    public void PageMembreExigeUneAuthentification()
    {
        var attribut = typeof(Assistant).GetCustomAttribute<AuthorizeAttribute>();

        attribut.ShouldNotBeNull();
        attribut.Policy.ShouldBeNull();
    }

    [Fact]
    public void PageAdminExigeLaPolitiqueAdministrateur()
    {
        var attribut = typeof(AssistantQa).GetCustomAttribute<AuthorizeAttribute>();

        attribut.ShouldNotBeNull();
        attribut.Policy.ShouldBe(Politiques.EstAdmin);
    }

    [Fact]
    public void LesDeuxPagesDeclarentLeurRoute()
    {
        var routesMembre = typeof(Assistant)
            .GetCustomAttributes<RouteAttribute>()
            .Select(route => route.Template)
            .ToList();
        var routesAdmin = typeof(AssistantQa)
            .GetCustomAttributes<RouteAttribute>()
            .Select(route => route.Template)
            .ToList();

        routesMembre.ShouldBe(["/assistant"]);
        routesAdmin.ShouldBe(["/admin/assistant/qa"]);
    }

    [Fact]
    public void BancDessaiAfficheLesLimitesSansSimulerUneCapacite()
    {
        using var contexte = new BunitContext();
        contexte.JSInterop.Mode = JSRuntimeMode.Loose;
        contexte.Services.AddSingleton<IAssistantApi, AssistantApiSansAppel>();
        contexte.SetRendererInfo(new RendererInfo("Static", isInteractive: false));

        var composant = contexte.Render<AssistantQa>();

        composant.Markup.ShouldContain("Mémoire de session uniquement");
        composant.Markup.ShouldContain("ne sont pas persistées");
        composant.Markup.ShouldContain("n'est pas exposé par les routes existantes");
        composant.Markup.ShouldContain("ne sont jamais affichés");
        composant.Markup.ShouldContain("Aucun renvoi automatique");
    }

    /// <summary>Substitut de rendu : toute invocation réseau est une erreur de test.</summary>
    private sealed class AssistantApiSansAppel : IAssistantApi
    {
        public Task<AssistantReponse> PoserQuestionAsync(
            string message,
            Guid? conversationId,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<PagedResult<AssistantConversationResume>> MesConversationsAsync(
            int page = 1,
            int taille = 20,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<AssistantConversationDetail> ObtenirConversationAsync(
            Guid id,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task SupprimerConversationAsync(
            Guid id,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task SignalerAsync(
            Guid messageId,
            string motif,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<AssistantAdminStats> StatistiquesAdminAsync(
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<PagedResult<AssistantSignalementDto>> SignalementsAsync(
            string? statut,
            int page,
            int taille,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task TraiterSignalementAsync(
            Guid id,
            string decision,
            string? commentaire,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<AssistantReindexResultatDto> ReindexerAsync(
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
