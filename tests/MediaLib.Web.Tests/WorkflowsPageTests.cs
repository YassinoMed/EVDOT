namespace MediaLib.Web.Tests;

using Bunit;
using MediaLib.Shared.Dto;
using MediaLib.Web.Client.Api;
using MediaLib.Web.Client.Pages.Admin;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

/// <summary>
/// E5 — page /admin/workflows : la liste des définitions s'affiche et le bouton
/// « Activer » appelle IWorkflowApi.ActiverAsync puis recharge la liste.
/// </summary>
public sealed class WorkflowsPageTests
{
    private static readonly WorkflowDefinitionDto Brouillon = new(
        Guid.Parse("11111111-1111-1111-1111-111111111111"),
        "validation-avis",
        "Validation des avis",
        "Avis en attente",
        1,
        "Brouillon",
        "avis.cree",
        """{"noeuds":[]}""",
        new DateTimeOffset(2026, 12, 13, 10, 0, 0, TimeSpan.Zero),
        new DateTimeOffset(2026, 12, 13, 10, 0, 0, TimeSpan.Zero));

    [Fact]
    public void LaPageListeLesDefinitionsDeWorkflow()
    {
        using var contexte = CreerContexte(out var api);

        var composant = contexte.Render<Workflows>();

        composant.Markup.ShouldContain("validation-avis");
        composant.Markup.ShouldContain("Validation des avis");
        composant.Markup.ShouldContain("avis.cree");
        composant.Markup.ShouldContain("Brouillon");
    }

    [Fact]
    public void CliquerSurActiverAppelleActiverAsyncEtRecharge()
    {
        using var contexte = CreerContexte(out var api);

        var composant = contexte.Render<Workflows>();
        var boutonActiver = composant.FindAll("button")
            .Single(bouton => bouton.TextContent.Contains("Activer"));
        boutonActiver.Click();

        composant.WaitForAssertion(() =>
        {
            api.IdActive.ShouldBe(Brouillon.Id);
            api.NombreListages.ShouldBeGreaterThanOrEqualTo(2); // chargement initial + rechargement
            composant.Markup.ShouldContain("est maintenant actif");
        });
    }

    private static BunitContext CreerContexte(out FakeWorkflowApi api)
    {
        var contexte = new BunitContext();
        contexte.JSInterop.Mode = JSRuntimeMode.Loose;
        api = new FakeWorkflowApi();
        contexte.Services.AddSingleton<IWorkflowApi>(api);
        return contexte;
    }

    private sealed class FakeWorkflowApi : IWorkflowApi
    {
        public Guid? IdActive { get; private set; }
        public int NombreListages { get; private set; }

        public Task<IReadOnlyList<WorkflowDefinitionDto>> ListerAsync(
            CancellationToken cancellationToken = default)
        {
            NombreListages++;
            return Task.FromResult<IReadOnlyList<WorkflowDefinitionDto>>([Brouillon]);
        }

        public Task<WorkflowDefinitionDto> CreerAsync(
            WorkflowCreationRequest demande,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Brouillon with { Cle = demande.Cle, Nom = demande.Nom });

        public Task<WorkflowDefinitionDto> ActiverAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            IdActive = id;
            return Task.FromResult(Brouillon with { Id = id, Statut = "Active" });
        }

        public Task<WorkflowDefinitionDto> DesactiverAsync(
            Guid id,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Brouillon with { Id = id, Statut = "Desactivee" });

        public Task ExecuterAsync(
            Guid id,
            WorkflowExecutionRequest demande,
            CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }
}
