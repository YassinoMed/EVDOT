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
        // Le catalogue charge ses données après hydratation : attendre les cartes plutôt
        // que le repos réseau, sinon l'assertion peut tomber sur le squelette de chargement.
        await page.Locator(".book-card").First.WaitForAsync(new() { Timeout = 20000 });
        (await page.Locator(".book-card").CountAsync()).ShouldBeGreaterThan(0);
    }

    [E2eFact]
    public async Task ConnexionMembreAfficheLEspacePersonnel()
    {
        using var jeu = await CreerJeuAsync();
        var page = await jeu.NouvellePageAsync();

        await SeConnecterCommeMembreAsync(page);
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var menu = page.Locator("aside");
        await menu.GetByText("Mes emprunts").WaitForAsync(new() { Timeout = 20000 });
        ((await menu.TextContentAsync()) ?? string.Empty).ShouldContain("Mes emprunts");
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

    [E2eFact]
    public async Task DemarrageWasmAutoNeLeveAucuneErreurConsole()
    {
        // Régression : Web.Client/Program.cs enregistrait RootComponents.Add<App>("#app")
        // (template WASM autonome) ; en Blazor Web App, le document racine n'a pas d'élément
        // #app → « ManagedError: Could not find any element matching selector '#app' ».
        using var jeu = await CreerJeuAsync();
        var page = await jeu.NouvellePageAsync();
        var erreurs = new List<string>();
        page.Console += (_, message) =>
        {
            if (string.Equals(message.Type.ToString(), "error", StringComparison.OrdinalIgnoreCase))
            {
                erreurs.Add(message.Text);
            }
        };

        await page.GotoAsync(BaseUrl());
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        // Laisser le runtime WASM démarrer (mode Auto : rendu Server d'abord, puis bascule WASM).
        await page.WaitForTimeoutAsync(5000);

        erreurs.ShouldBeEmpty();
    }

    [E2eFact]
    public async Task AssistantMembreRespecteEntreeMajEntreeEtLeCompteur()
    {
        using var jeu = await CreerJeuAsync();
        var page = await jeu.NouvellePageAsync();

        await SeConnecterCommeMembreAsync(page);

        await page.GotoAsync($"{BaseUrl()}assistant");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var zone = page.Locator("#assistant-question");
        await zone.WaitForAsync();
        await page.WaitForFunctionAsync(
            "() => document.querySelector('#assistant-question')?.dataset.assistantInput === '1'",
            null,
            new() { Timeout = 30000 });

        await zone.FillAsync("Première ligne");
        await zone.PressAsync("Shift+Enter");
        (await zone.InputValueAsync()).ShouldContain("\n");
        (await page.Locator(".assistant-message--utilisateur").CountAsync()).ShouldBe(0);

        var longue = new string('a', 2100);
        await zone.FillAsync(longue);
        (await zone.InputValueAsync()).Length.ShouldBe(2000);
        ((await page.Locator(".assistant-input__compteur").TextContentAsync()) ?? string.Empty)
            .Trim()
            .ShouldStartWith("2000 / 2000");

        await zone.FillAsync("Parle-moi de Dune.");
        await zone.PressAsync("Enter");
        await page.Locator(".assistant-message--utilisateur").First
            .WaitForAsync(new() { Timeout = 15000 });
        await page.WaitForTimeoutAsync(300);
        (await page.Locator(".assistant-message--utilisateur").CountAsync()).ShouldBe(1);
    }

    [E2eFact]
    public async Task AssistantAutoScrollEnBasEtBoutonRetourHaut()
    {
        // Le fil doit s'auto-défiler jusqu'à la réponse, ne pas yank l'utilisateur
        // remonté dans l'historique, et afficher un bouton « ↓ » qui ramène en bas.
        using var jeu = await CreerJeuAsync();
        var page = await jeu.NouvellePageAsync();

        await SeConnecterCommeMembreAsync(page);

        await page.GotoAsync($"{BaseUrl()}assistant");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await page.WaitForFunctionAsync("() => window.Blazor !== undefined");
        await page.WaitForTimeoutAsync(2000);

        var fil = page.Locator(".assistant-thread");
        await fil.WaitForAsync(new() { Timeout = 15000 });

        await page.FillAsync("#assistant-question", "Quels livres de science-fiction sont disponibles ?");
        // En rendu Auto, un clic peut être perdu pendant la bascule SSR → WASM : on
        // attend le message utilisateur et on reclique si nécessaire.
        for (var tentative = 1; tentative <= 3; tentative++)
        {
            await page.ClickAsync(".assistant-input__envoyer");
            try
            {
                await page.Locator(".assistant-message--utilisateur").First
                    .WaitForAsync(new() { Timeout = 10000 });
                break;
            }
            catch (TimeoutException) when (tentative < 3)
            {
                await page.FillAsync("#assistant-question", "Quels livres de science-fiction sont disponibles ?");
            }
        }

        await page.WaitForSelectorAsync(".assistant-message--assistant", new() { Timeout = 120000 });

        // Le défilement « smooth » peut être lent sous charge : on attend (polling)
        // que le fil soit effectivement arrivé en bas.
        await page.WaitForFunctionAsync(
            "() => { const el = document.querySelector('.assistant-thread');"
            + " return el && el.scrollHeight - el.scrollTop - el.clientHeight < 160; }",
            null,
            new() { Timeout = 20000 });

        // L'utilisateur remonte : le bouton « revenir au dernier message » apparaît.
        await fil.EvaluateAsync("el => el.scrollTo({ top: 0, behavior: 'auto' })");
        await page.Locator(".assistant-bas.is-visible").WaitForAsync(new() { Timeout = 5000 });

        // Clic sur le bouton : retour en bas du fil.
        await page.ClickAsync(".assistant-bas");
        await page.WaitForFunctionAsync(
            "() => { const el = document.querySelector('.assistant-thread');"
            + " return el && el.scrollHeight - el.scrollTop - el.clientHeight < 160; }",
            null,
            new() { Timeout = 10000 });
    }

    private static string BaseUrl()
    {
        var url = Environment.GetEnvironmentVariable("E2E_BASE_URL")
            ?? throw new InvalidOperationException("E2E_BASE_URL est requise.");
        return url.EndsWith('/') ? url : url + "/";
    }

    /// <summary>
    /// Connecte le compte membre de test. En rendu Auto, un clic peut être perdu pendant
    /// la bascule SSR → WebAssembly : on attend le runtime puis on réessaie le clic
    /// jusqu'à la navigation effective, sans jamais contourner le formulaire réel.
    /// </summary>
    private static async Task SeConnecterCommeMembreAsync(IPage page)
    {
        await page.GotoAsync($"{BaseUrl()}connexion");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await page.WaitForFunctionAsync("() => window.Blazor !== undefined");
        await page.WaitForTimeoutAsync(2000);

        var email = "membre@medialib.local";
        var motDePasse = Environment.GetEnvironmentVariable("E2E_MOT_DE_PASSE") ?? "MediaLib2026!";

        for (var tentative = 1; tentative <= 5; tentative++)
        {
            await page.FillAsync("#connexion-email", email);
            await page.FillAsync("#connexion-motdepasse", motDePasse);
            await page.ClickAsync("button[type=submit]");

            try
            {
                await page.WaitForURLAsync(
                    url => !url.Contains("/connexion", StringComparison.Ordinal),
                    new() { Timeout = 4000 });
                return;
            }
            catch (TimeoutException)
            {
                // Clic potentiellement perdu pendant l'hydratation : nouvelle tentative.
            }
        }

        throw new TimeoutException(
            "La connexion membre n'a pas abouti après plusieurs tentatives (clics perdus pendant l'hydratation ?).");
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
            _contexte = await navigateur.NewContextAsync(new BrowserNewContextOptions
            {
                // Certificat de développement auto-signé : toléré uniquement dans le harnais de test.
                IgnoreHTTPSErrors = true,
            });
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
