namespace MediaLib.E2E;

using Xunit;

/// <summary>
/// Test Playwright de bout en bout : exécuté uniquement lorsque E2E_BASE_URL pointe
/// vers une application démarrée (ex. E2E_BASE_URL=https://localhost:5082).
/// </summary>
[Trait("Categorie", "E2E")]
public sealed class E2eFactAttribute : FactAttribute
{
    public E2eFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("E2E_BASE_URL")))
        {
            Skip = "Définir E2E_BASE_URL (et installer les navigateurs : pwsh bin/Debug/net10.0/playwright.ps1 install) pour exécuter les tests E2E.";
        }
    }
}
