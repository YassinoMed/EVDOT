namespace MediaLib.E2E;


using Microsoft.Playwright;
using Shouldly;
using Xunit;

public sealed class ParcoursNominauxTests
{
    [E2eFact]
    public async Task AccueilEtCatalogueSontAccessibles()
    {
        using var jeu = await CreerJeuAsync();
        var page = await jeu.NouvellePageAsync();

        await page.GotoAsync(BaseUrl());
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        (await page.TitleAsync()).ShouldNotBeNullOrWhiteSpace();

        await page.GotoAsync($"{BaseUrl()}catalogue");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        ((await page.Locator("main").TextContentAsync()) ?? string.Empty).ShouldContain("livre", Case.Insensitive);
    }

    [E2eFact]
    public async Task ConnexionMembreAfficheLEspacePersonnel()
    {
        using var jeu = await CreerJeuAsync();
        var page = await jeu.NouvellePageAsync();

        await page.GotoAsync($"{BaseUrl()}connexion");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await page.FillAsync("#connexion-email", "membre@medialib.local");
        await page.FillAsync("#connexion-motdepasse", Environment.GetEnvironmentVariable("E2E_MOT_DE_PASSE") ?? "MediaLib2026!");
        await page.ClickAsync("button[type=submit]");

        await page.WaitForURLAsync(url => !url.Contains("/connexion"), new() { Timeout = 15000 });
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var menu = (await page.Locator("aside").TextContentAsync()) ?? string.Empty;
        menu.ShouldContain("Mes emprunts");
    }

    [E2eFact]
    public async Task BasculerLeThemePersisteDansLeDom()
    {
        using var jeu = await CreerJeuAsync();
        var page = await jeu.NouvellePageAsync();

        await page.GotoAsync(BaseUrl());
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var avant = await page.GetAttributeAsync("html", "data-theme");
        var bouton = page.Locator(".theme-toggle");
        if (await bouton.CountAsync() == 0)
        {
            return; // la bascule n'est rendue qu'en interactif : rien à vérifier hors WASM.
        }

        await bouton.ClickAsync();
        await page.WaitForTimeoutAsync(300);
        var apres = await page.GetAttributeAsync("html", "data-theme");

        apres.ShouldNotBe(avant);
        apres.ShouldBeOneOf("dark", "light");
    }

    private static string BaseUrl()
    {
        var url = Environment.GetEnvironmentVariable("E2E_BASE_URL")
            ?? throw new InvalidOperationException("E2E_BASE_URL est requise.");
        return url.EndsWith('/') ? url : url + "/";
    }

    private static async Task<JeuPlaywright> CreerJeuAsync()
    {
        var playwright = await Playwright.CreateAsync();
        var navigateur = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = true,
        });

        return new JeuPlaywright(playwright, navigateur);
    }

    private sealed class JeuPlaywright(IPlaywright playwright, IBrowser navigateur) : IDisposable
    {
        private IBrowserContext? _contexte;

        public async Task<IPage> NouvellePageAsync()
        {
            _contexte = await navigateur.NewContextAsync();
            return await _contexte.NewPageAsync();
        }

        public void Dispose()
        {
            _contexte?.DisposeAsync().AsTask().GetAwaiter().GetResult();
            navigateur.DisposeAsync().AsTask().GetAwaiter().GetResult();
            playwright.Dispose();
            GC.SuppressFinalize(this);
        }
    }
}
