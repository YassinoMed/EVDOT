namespace MediaLib.Application.Tests.Assistant;

using MediaLib.Application.Assistant;
using Shouldly;
using Xunit;

public sealed class AssistantRetrieverTests
{
    [Fact]
    public void NoterClasseParScoreHybrideEtLimiteLesResultats()
    {
        var pertinent = AssistantEssai.Chunk(Guid.NewGuid(), "Dune", "Dune est un roman de science-fiction sur Arrakis.", sourceId: "1");
        var moinsPertinent = AssistantEssai.Chunk(Guid.NewGuid(), "Cuisine", "Le livre de cuisine propose des recettes.", sourceId: "2");
        var vecteur = new float[] { 1, 0, 0, 0 };

        var resultats = AssistantRetriever.Noter(
            [moinsPertinent, pertinent],
            vecteur,
            "dune science-fiction",
            limite: 1);

        resultats.ShouldHaveSingleItem();
        resultats[0].Chunk.SourceId.ShouldBe("1");
        resultats[0].Score.ShouldBeGreaterThan(0);
    }

    [Fact]
    public void NoterSansVecteurUtiliseLeScoreLexicalPur()
    {
        var pertinent = AssistantEssai.Chunk(Guid.NewGuid(), "Dune", "Roman de science-fiction d'Herbert.", sourceId: "1");
        var autre = AssistantEssai.Chunk(Guid.NewGuid(), "Exemplaires", "Inventaire des exemplaires physiques.", sourceId: "2");

        var resultats = AssistantRetriever.Noter([autre, pertinent], null, "dune exemplaires", limite: 2);

        resultats.Count.ShouldBe(2);
        resultats.Select(r => r.Chunk.SourceId).ShouldContain("1");
        resultats.Select(r => r.Chunk.SourceId).ShouldContain("2");
        resultats[0].Score.ShouldBeGreaterThanOrEqualTo(resultats[1].Score);
    }

    [Fact]
    public void CosinusCalculeLaSimilariteNormale()
    {
        AssistantRetriever.Cosinus([1, 0], [1, 0]).ShouldBe(1.0, 0.0001);
        AssistantRetriever.Cosinus([1, 0], [0, 1]).ShouldBe(0.0, 0.0001);
        AssistantRetriever.Cosinus([0, 0], [1, 0]).ShouldBe(0.0, 0.0001);
    }

    [Fact]
    public void CosinusNegatifEstBorneAZero()
    {
        AssistantRetriever.Cosinus([1f, 0f], [-1f, 0f]).ShouldBe(0d, 0.0001);
    }

    [Fact]
    public void CosinusDimensionsIncompatiblesOuNonFiniesRetourneZero()
    {
        AssistantRetriever.Cosinus([1f], [1f, 0f]).ShouldBe(0d);
        AssistantRetriever.Cosinus([float.NaN], [1f]).ShouldBe(0d);
        AssistantRetriever.Cosinus([float.PositiveInfinity], [1f]).ShouldBe(0d);
    }

    [Fact]
    public void TokeniserNormaliseAccentsEtRetireLesMotsVides()
    {
        var jetons = AssistantRetriever.Tokeniser("Quels sont les livres de science-fiction d'Asimov ?");

        jetons.ShouldNotContain("les");
        jetons.ShouldContain("science");
        jetons.ShouldContain("fiction");
        jetons.ShouldContain("asimov");
    }
}
