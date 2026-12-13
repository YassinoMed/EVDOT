namespace MediaLib.Application.Tests.Recommendations;

using MediaLib.Application.Recommendations;
using Shouldly;
using Xunit;

/// <summary>
/// ML3-T08b — Mesures de qualité du moteur hybride sur datasets connus
/// (aucune revendication de qualité sans mesure).
/// </summary>
public sealed class MesureQualiteRecommandationsTests
{
    [Fact]
    public void PrecisionAtKTroisPertinentsSurCinqVautSoixantePourcent()
    {
        MetriquesQualiteRecommandations.PrecisionAtK(3, 5).ShouldBe(0.6, 0.0001);
    }

    [Fact]
    public void PrecisionAtKGardeKNonPositif()
    {
        MetriquesQualiteRecommandations.PrecisionAtK(3, 0).ShouldBe(0);
    }

    [Fact]
    public void NdcgAtKParfaitVautUn()
    {
        var ndcg = MetriquesQualiteRecommandations.NdcgAtK([1, 1, 0], [1, 1, 0], 3);

        ndcg.ShouldBe(1.0, 0.0001);
    }

    [Fact]
    public void NdcgAtKPenaliseLeDesordre()
    {
        // Réel [0,1,1] : DCG = 0 + 1/log2(3) + 1/log2(4) = 1.1309 ;
        // idéal [1,1,0] : DCG = 1 + 1/log2(3) = 1.6309 → ≈ 0.6934.
        var ndcg = MetriquesQualiteRecommandations.NdcgAtK([0, 1, 1], [1, 1, 0], 3);

        ndcg.ShouldBe(0.6934, 0.001);
    }

    [Fact]
    public void NdcgAtKGardeKNonPositifEtIdealVide()
    {
        MetriquesQualiteRecommandations.NdcgAtK([1, 1], [1, 1], 0).ShouldBe(0);
        MetriquesQualiteRecommandations.NdcgAtK([1, 1], [], 2).ShouldBe(0);
    }

    [Fact]
    public void CoverageQuatreLivresSurDixVautQuarantePourcent()
    {
        MetriquesQualiteRecommandations.Coverage(4, 10).ShouldBe(0.4, 0.0001);
        MetriquesQualiteRecommandations.Coverage(1, 0).ShouldBe(0);
    }
}
