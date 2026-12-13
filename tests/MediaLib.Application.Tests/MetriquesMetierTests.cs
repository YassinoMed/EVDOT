namespace MediaLib.Application.Tests;

using MediaLib.Application.Observabilite;
using Shouldly;
using Xunit;

/// <summary>
/// ML3-T03 (Phase 2 — observabilité) — les métriques métier émettent des compteurs
/// simples avec des dimensions non sensibles uniquement (jamais d'identifiant
/// utilisateur ni de contenu, ML3-004) : la décision de modération est limitée à
/// « approuve »/« refuse » et le meter porte le nom prévu « MediaLib.Metier ».
/// </summary>
public sealed class MetriquesMetierTests
{
    [Fact]
    public void MeterPorteLeNomPrevuPourLePipelineOtel()
    {
        MetriquesMetier.MeterName.ShouldBe("MediaLib.Metier");
        MetriquesMetier.LivresCrees.Name.ShouldBe("medialib.metier.livres.crees");
        MetriquesMetier.EmpruntsCrees.Name.ShouldBe("medialib.metier.emprunts.crees");
        MetriquesMetier.AvisModeres.Name.ShouldBe("medialib.metier.avis.moderes");
    }

    [Fact]
    public void EvenementsMetierIncremententLeursCompteurs()
    {
        MetriquesMetier.LivreCree();
        MetriquesMetier.EmpruntCree();
        MetriquesMetier.EmpruntRetourne();
        MetriquesMetier.EmpruntProlonge();
        MetriquesMetier.ReservationCreee();
        MetriquesMetier.ReservationAnnulee();
        MetriquesMetier.AmendePayee();
        MetriquesMetier.AmendeAnnulee();
        MetriquesMetier.FavoriAjoute();
        MetriquesMetier.AvisPublie();

        MetriquesMetier.LivresCreesValeur.ShouldBeGreaterThanOrEqualTo(1);
        MetriquesMetier.EmpruntsCreesValeur.ShouldBeGreaterThanOrEqualTo(1);
        MetriquesMetier.EmpruntsRetournesValeur.ShouldBeGreaterThanOrEqualTo(1);
        MetriquesMetier.EmpruntsProlongesValeur.ShouldBeGreaterThanOrEqualTo(1);
        MetriquesMetier.ReservationsCreeesValeur.ShouldBeGreaterThanOrEqualTo(1);
        MetriquesMetier.ReservationsAnnuleesValeur.ShouldBeGreaterThanOrEqualTo(1);
        MetriquesMetier.AmendesPayeesValeur.ShouldBeGreaterThanOrEqualTo(1);
        MetriquesMetier.AmendesAnnuleesValeur.ShouldBeGreaterThanOrEqualTo(1);
        MetriquesMetier.FavorisAjoutesValeur.ShouldBeGreaterThanOrEqualTo(1);
        MetriquesMetier.AvisPubliesValeur.ShouldBeGreaterThanOrEqualTo(1);
    }

    [Fact]
    public void AvisModereNExporteQueLaDecisionNonSensible()
    {
        MetriquesMetier.AvisModere("approuve");

        MetriquesMetier.AvisModeresValeur.ShouldBeGreaterThanOrEqualTo(1);
        MetriquesMetier.AvisModerationDecision.ShouldBe("approuve");
        MetriquesMetier.AvisModerationDecision.ShouldBeOneOf("approuve", "refuse");
    }

    [Fact]
    public void PointsAncragePhases34Existent()
    {
        // Phases 3-4 (recommandations/workflows) réutiliseront ces instruments.
        MetriquesMetier.RecommandationsGenerees.Name.ShouldBe("medialib.metier.recommandations.generees");
        MetriquesMetier.RecommandationGenerationDuration.Name.ShouldBe("medialib.metier.recommandation.generation.duration");
        MetriquesMetier.WorkflowsExecutions.Name.ShouldBe("medialib.metier.workflows.executions");
        MetriquesMetier.WorkflowExecutionDuration.Name.ShouldBe("medialib.metier.workflow.execution.duration");
    }
}
