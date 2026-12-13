namespace MediaLib.Web.Tests;

using System.Net;
using System.Text.Json;
using MediaLib.Shared.Dto;
using MediaLib.Web.Client.Api;
using MediaLib.Web.Client.Components.Assistant;
using Shouldly;
using Xunit;

public sealed class AssistantMarkdownTests
{
    [Fact]
    public void ParseurReconnaitGrasItaliqueCodeEtListes()
    {
        var blocs = AssistantMarkdownParser.Analyser(
            "**Fort** et *doux* avec `code`\n\n- un\n- deux\n\n1. premier\n2. second");

        blocs.Count.ShouldBe(3);

        var paragraphe = blocs[0].ShouldBeOfType<MarkdownParagraphe>();
        paragraphe.Inlines.Any(inline => inline.Gras && inline.Texte == "Fort").ShouldBeTrue();
        paragraphe.Inlines.Any(inline => inline.Italique && inline.Texte == "doux").ShouldBeTrue();
        paragraphe.Inlines.Any(inline => inline.Code && inline.Texte == "code").ShouldBeTrue();

        var puces = blocs[1].ShouldBeOfType<MarkdownListe>();
        puces.Numerotee.ShouldBeFalse();
        puces.Elements.Count.ShouldBe(2);

        var numerotee = blocs[2].ShouldBeOfType<MarkdownListe>();
        numerotee.Numerotee.ShouldBeTrue();
        numerotee.Elements.Count.ShouldBe(2);
    }

    [Fact]
    public void MarqueurConnuEstDistingueDuMarqueurInvente()
    {
        var blocs = AssistantMarkdownParser.Analyser(
            "Voir [S1], [S9] et [A3].",
            ["S1", "A3"]);

        var paragraphe = blocs.Single().ShouldBeOfType<MarkdownParagraphe>();
        var citations = paragraphe.Inlines.Where(inline => inline.Citation is not null).ToList();

        citations.Count.ShouldBe(3);
        citations.Single(inline => inline.Citation == "[S1]").CitationConnue.ShouldBeTrue();
        citations.Single(inline => inline.Citation == "[A3]").CitationConnue.ShouldBeTrue();
        citations.Single(inline => inline.Citation == "[S9]").CitationConnue.ShouldBeFalse();
    }

    [Fact]
    public void HtmlResteDuTexteBrutSansInterpretation()
    {
        const string source = "<script>alert(1)</script> <img src=x onerror=alert(1)>";

        var blocs = AssistantMarkdownParser.Analyser(source);
        var paragraphe = blocs.Single().ShouldBeOfType<MarkdownParagraphe>();

        string.Concat(paragraphe.Inlines.Select(inline => inline.Texte)).ShouldBe(source);
        paragraphe.Inlines.Any(inline => inline.Code || inline.Gras || inline.Italique).ShouldBeFalse();
    }

    [Fact]
    public void AnalyseBorneLaLongueurDuContenu()
    {
        var blocs = AssistantMarkdownParser.Analyser(new string('a', AssistantMarkdownParser.LongueurMax + 2000));

        var paragraphe = blocs.Single().ShouldBeOfType<MarkdownParagraphe>();
        string.Concat(paragraphe.Inlines.Select(inline => inline.Texte))
            .Length.ShouldBe(AssistantMarkdownParser.LongueurMax);
    }

    [Fact]
    public void ExtractionDesMarqueursIgnoreLesDoublons()
    {
        var marqueurs = AssistantMarkdownParser.ExtraireMarqueurs("[S1] puis [P2] puis [S1].");

        marqueurs.ShouldBe(["[S1]", "[P2]"]);
    }

    [Theory]
    [InlineData("/livres/42", true)]
    [InlineData("https://exemple.test/notice/42", true)]
    [InlineData("http://exemple.test/notice/42", true)]
    [InlineData("/auteurs/3", false)]
    [InlineData("/categories/2", false)]
    [InlineData("/livres/42?retour=1", false)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("data:text/html,<script>alert(1)</script>", false)]
    [InlineData("//exemple.test/evasion", false)]
    [InlineData("evasion/relative", false)]
    public void PolitiqueDeLiensNAccepteQueLesRoutesEtSchemasAutorises(
        string url,
        bool attendu)
    {
        var resultat = AssistantLinkPolicy.Resoudre(url);

        (resultat is not null).ShouldBe(attendu);
    }

    [Fact]
    public void PolitiqueDeLiensDetecteLesUrlsExternes()
    {
        AssistantLinkPolicy.EstExterne("https://exemple.test").ShouldBeTrue();
        AssistantLinkPolicy.EstExterne("/livres/1").ShouldBeFalse();
    }

    [Fact]
    public void Erreur401ProposeLaReconnexionAvecRetour()
    {
        var erreur = AssistantErrorMapper.Depuis(
            new ApiException(HttpStatusCode.Unauthorized, "Non authentifié", null, ErreursVides(), "auth-requise"));

        erreur.ActionUrl.ShouldNotBeNull();
        erreur.ActionUrl.ShouldContain("/connexion?returnUrl=");
        erreur.ActionUrl.ShouldContain(Uri.EscapeDataString("/assistant"));
        erreur.ActionLibelle.ShouldBe("Se reconnecter");
    }

    [Fact]
    public void Erreur429QuotaExposeLePlafondJournalier()
    {
        var erreur = AssistantErrorMapper.Depuis(
            new ApiException(HttpStatusCode.TooManyRequests, "Quota", null, ErreursVides(), "assistant-quota-journalier"));

        erreur.Message.ShouldContain("100 questions");
        erreur.Statut.ShouldBe(429);
    }

    [Fact]
    public void Erreur503AutoriseUneRepriseManuelle()
    {
        var erreur = AssistantErrorMapper.Depuis(
            new ApiException(HttpStatusCode.ServiceUnavailable, "Indisponible", null, ErreursVides(), "assistant-indisponible"));

        erreur.ReprisePossible.ShouldBeTrue();
        erreur.Message.ShouldContain("indisponible");
    }

    [Fact]
    public void Erreur409LimiteDeConversationsEstExplicite()
    {
        var erreur = AssistantErrorMapper.Depuis(
            new ApiException(HttpStatusCode.Conflict, "Conflit", null, ErreursVides(), "assistant-limite-conversations"));

        erreur.Message.ShouldContain("50 conversations");
        erreur.Message.ShouldContain("Supprimez une conversation");
    }

    [Fact]
    public void Erreur404ConversationSignaleLaDisparition()
    {
        var erreur = AssistantErrorMapper.Depuis(
            new ApiException(HttpStatusCode.NotFound, "Introuvable", null, ErreursVides(), "assistant-conversation-introuvable"));

        erreur.Message.ShouldContain("n'existe plus");
    }

    [Fact]
    public void Erreur400ReprendLePremierMessageDeValidation()
    {
        var erreur = AssistantErrorMapper.Depuis(
            new ApiException(
                HttpStatusCode.BadRequest,
                "Validation",
                null,
                new Dictionary<string, string[]>
                {
                    ["Message"] = ["La question doit contenir entre 2 et 2000 caractères."],
                }));

        erreur.Message.ShouldBe("La question doit contenir entre 2 et 2000 caractères.");
    }

    [Fact]
    public void PanneReseauEtReponseInvalideSontPresenteesSansDetailInterne()
    {
        var reseau = AssistantErrorMapper.Depuis(new HttpRequestException("adresse interne 10.0.0.1"));
        var json = AssistantErrorMapper.Depuis(new JsonException("token=secret"));

        reseau.Message.ShouldNotContain("10.0.0.1");
        reseau.ReprisePossible.ShouldBeTrue();
        json.Message.ShouldNotContain("secret");
        json.ReprisePossible.ShouldBeTrue();
    }

    [Fact]
    public void EvaluationSessionNeCompteQueLesConstatsObservables()
    {
        var reponse = new AssistantReponse(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Voir [S1], [S2] et [S9].",
            "Local",
            [
                new AssistantSourceDto("s1", "livre", "1", "Dune", "/livres/1", "Extrait"),
                new AssistantSourceDto("s2", "auteur", "2", "Frank Herbert", "/auteurs/2", "Extrait"),
            ],
            [
                new AssistantCitationDto("S1", "livre", "Dune", "/livres/1", "Extrait"),
                new AssistantCitationDto("S2", "auteur", "Frank Herbert", "/auteurs/2", "Extrait"),
            ],
            DateTimeOffset.Now,
            "modele-test",
            12,
            34,
            56);

        var evaluation = AssistantEvaluationSession.Depuis("Une question", reponse, DateTimeOffset.Now);

        evaluation.Marqueurs.ShouldBe(["[S1]", "[S2]", "[S9]"]);
        evaluation.MarqueursInconnus.ShouldBe(["[S9]"]);
        evaluation.Citations.ShouldBe(2);
        evaluation.Sources.ShouldBe(2);
        evaluation.LiensCliquables.ShouldBe(1);
        evaluation.LiensRejetes.ShouldBe(1);
        evaluation.CitationsSansLien.ShouldBeTrue();
        evaluation.ReponseVide.ShouldBeFalse();
        evaluation.Fournisseur.ShouldBe("Local");
        evaluation.Modele.ShouldBe("modele-test");
        evaluation.LatenceMs.ShouldBe(56);
        evaluation.JetonsEntree.ShouldBe(12);
        evaluation.JetonsSortie.ShouldBe(34);
    }

    [Fact]
    public void EvaluationSessionSignaleUneReponseVide()
    {
        var reponse = new AssistantReponse(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "   ",
            "Local",
            [],
            [],
            DateTimeOffset.Now);

        var evaluation = AssistantEvaluationSession.Depuis("Question", reponse, DateTimeOffset.Now);

        evaluation.ReponseVide.ShouldBeTrue();
        evaluation.Marqueurs.ShouldBeEmpty();
        evaluation.MarqueursInconnus.ShouldBeEmpty();
        evaluation.Citations.ShouldBe(0);
    }

    private static Dictionary<string, string[]> ErreursVides() =>
        new();
}
