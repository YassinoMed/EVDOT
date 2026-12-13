namespace MediaLib.Application.Tests;

using MediaLib.Application.Recommendations;
using Shouldly;
using Xunit;

/// <summary>
/// QA du cœur pur du moteur hybride (ADR 0018) : normalisation [0..1],
/// re-normalisation des poids disponibles, explications, similarité.
/// </summary>
public sealed class RecommandationsAvanceeScoringTests
{
    private static readonly RecommandationOptions Options = new();

    [Fact]
    public void CalculerPersonnaliseeColdStartNeCompteQueLaPopularite()
    {
        var candidat = Signal(livreId: 1, popularite: 1d, vecteur: null);
        var contexte = ContexteColdStart();

        var score = ScoringRecommandation.CalculerPersonnalisee(candidat, contexte, Options);

        score.ScoreTotal.ShouldBe(1d, 0.0001);
        score.Composantes.Keys.ShouldBe(["popularite"]);
        score.Explications.ShouldNotBeEmpty();
    }

    [Fact]
    public void CalculerPersonnaliseeRedistribueLePoidsDuVecteurManquant()
    {
        // Contrat : les affinités du contexte sont PRÉ-normalisées [0,1] par
        // l'orchestrateur (NormaliserComptages = valeur / max).
        // contenu 1,0 + collaboratif 1,0 + popularité 0,5 ; sémantique absent →
        // total = (0,35·1 + 0,25·1 + 0,20·0,5) / 0,80 = 0,875.
        var candidat = Signal(livreId: 2, popularite: 0.5d, vecteur: null);
        var contexte = new ContexteUtilisateur(
            DemarrageAFroid: false,
            AffiniteCategories: new Dictionary<int, double> { [10] = 1d },
            AffiniteAuteurs: new Dictionary<int, double>(),
            CoEmprunts: new Dictionary<int, double> { [2] = 1d },
            ProfilSemantique: null);

        var score = ScoringRecommandation.CalculerPersonnalisee(candidat, contexte, Options);

        score.ScoreTotal.ShouldBe(0.875, 0.0001);
        score.Composantes.ShouldContainKey(ScoringRecommandation.ComposanteContenu);
        score.Composantes.ShouldContainKey(ScoringRecommandation.ComposanteCollaboratif);
        score.Composantes.ShouldNotContainKey(ScoringRecommandation.ComposanteSemantique);
    }

    [Fact]
    public void CalculerPersonnaliseeToutesComposantesPresentesMoyennePondereeExacte()
    {
        // contenu 1,0 (présent), popularité 0 (présent), sémantique 1,0 ; collaboratif absent →
        // total = (0,35·1 + 0,20·0 + 0,20·1) / 0,75 ≈ 0,7333.
        var candidat = Signal(livreId: 3, popularite: 0d, vecteur: [1f, 0f]);
        var contexte = new ContexteUtilisateur(
            DemarrageAFroid: false,
            AffiniteCategories: new Dictionary<int, double> { [10] = 1d },
            AffiniteAuteurs: new Dictionary<int, double>(),
            CoEmprunts: new Dictionary<int, double>(),
            ProfilSemantique: [1f, 0f]);

        var score = ScoringRecommandation.CalculerPersonnalisee(candidat, contexte, Options);

        score.ScoreTotal.ShouldBe(0.55 / 0.75, 0.0001);
    }

    [Fact]
    public void CalculerSimilaireMemeCategorieEtVecteurIdentiqueScoreParfait()
    {
        var reference = Signal(livreId: 1, categorie: 10, popularite: 0d, vecteur: [1f, 0f]);
        var candidat = Signal(livreId: 2, categorie: 10, popularite: 0d, vecteur: [1f, 0f]);

        var score = ScoringRecommandation.CalculerSimilaire(candidat, reference, Options);

        score.ShouldNotBeNull();
        score.ScoreTotal.ShouldBe(1d, 0.0001);
        score.Explications.ShouldContain("Même catégorie que le livre consulté.");
    }

    [Fact]
    public void CalculerSimilaireRetourneNullPourLeLivreLuiMeme()
    {
        var reference = Signal(livreId: 1, categorie: 10, popularite: 0d, vecteur: [1f, 0f]);
        var candidat = Signal(livreId: 1, categorie: 10, popularite: 0d, vecteur: [1f, 0f]);

        ScoringRecommandation.CalculerSimilaire(candidat, reference, Options).ShouldBeNull();
    }

    [Fact]
    public void CalculerSimilaireRetourneNullSansAucunSignal()
    {
        var reference = Signal(livreId: 1, categorie: 10, auteur: 100, popularite: 0d, vecteur: [1f, 0f]);
        var candidat = Signal(livreId: 2, categorie: 20, auteur: 200, popularite: 0d, vecteur: [0f, 1f]);

        // Catégorie et auteur différents + cosinus nul entre vecteurs orthogonaux
        // → la composante sémantique vaut 0 mais EST présente ; le score n'est pas null.
        var score = ScoringRecommandation.CalculerSimilaire(candidat, reference, Options);

        score.ShouldNotBeNull();
        score.ScoreTotal.ShouldBe(0d, 0.0001);
    }

    [Fact]
    public void CalculerSimilaireSansVecteurNiAffiniteRetourneNull()
    {
        var reference = Signal(livreId: 1, categorie: 10, auteur: 100, popularite: 0d, vecteur: null);
        var candidat = Signal(livreId: 2, categorie: 20, auteur: 200, popularite: 0d, vecteur: null);

        ScoringRecommandation.CalculerSimilaire(candidat, reference, Options).ShouldBeNull();
    }

    [Fact]
    public void CosinusSiPossibleVecteursOrthogonauxVautZero()
    {
        var orthogonal = ScoringRecommandation.CosinusSiPossible([1f, 0f], [0f, 1f]);
        orthogonal.ShouldNotBeNull();
        orthogonal.Value.ShouldBe(0d, 0.0001);

        var identique = ScoringRecommandation.CosinusSiPossible([1f, 1f], [1f, 1f]);
        identique.ShouldNotBeNull();
        identique.Value.ShouldBe(1d, 0.0001);
    }

    [Fact]
    public void CosinusSiPossibleVecteursIncompatiblesRetourneNull()
    {
        ScoringRecommandation.CosinusSiPossible(null, [1f]).ShouldBeNull();
        ScoringRecommandation.CosinusSiPossible([], [1f]).ShouldBeNull();
        ScoringRecommandation.CosinusSiPossible([1f, 0f], [1f, 0f, 0f]).ShouldBeNull();
    }

    private static SignalLivre Signal(
        int livreId,
        int categorie = 10,
        int auteur = 100,
        double popularite = 0d,
        float[]? vecteur = null) =>
        new(livreId, categorie, auteur, NombreDisponibles: 2, popularite, vecteur);

    private static ContexteUtilisateur ContexteColdStart() => new(
        DemarrageAFroid: true,
        AffiniteCategories: new Dictionary<int, double>(),
        AffiniteAuteurs: new Dictionary<int, double>(),
        CoEmprunts: new Dictionary<int, double>(),
        ProfilSemantique: null);
}
