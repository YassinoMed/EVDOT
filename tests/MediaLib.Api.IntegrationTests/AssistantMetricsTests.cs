namespace MediaLib.Api.IntegrationTests;

using MediaLib.Infrastructure.Assistant;
using Shouldly;
using Xunit;

/// <summary>
/// ML3-T02 — Les métriques OTel de l'assistant portent des valeurs numériques
/// simples (comptages, latences) avec des dimensions non sensibles
/// (usage/fournisseur), jamais de contenu de prompt ni de données personnelles
/// (ML3-004).
/// </summary>
public sealed class AssistantMetricsTests
{
    [Fact]
    public void EnregistrerGenerationEmetCompteurEtLatence()
    {
        AssistantMetrics.EnregistrerGeneration("nvidia", 1.25);

        AssistantMetrics.GenerationsValeur.ShouldBe(1);
        AssistantMetrics.LatenceGenerationValeur.ShouldBeGreaterThan(1.2);
        AssistantMetrics.LatenceGenerationValeur.ShouldBeLessThan(1.3);
    }

    [Fact]
    public void EnregistrerSecoursEmetLeFournisseurPrimaire()
    {
        AssistantMetrics.EnregistrerSecours("gemini");

        AssistantMetrics.SecoursValeur.ShouldBe(1);
    }

    [Fact]
    public void EnregistrerEmbeddingsEmetLUsage()
    {
        AssistantMetrics.EnregistrerEmbeddings(25, "document", 0.5);

        AssistantMetrics.EmbeddingsValeur.ShouldBe(25);
        AssistantMetrics.LatenceEmbeddingValeur.ShouldBe(0.5);
    }
}
