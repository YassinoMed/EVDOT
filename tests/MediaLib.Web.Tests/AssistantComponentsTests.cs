namespace MediaLib.Web.Tests;

using Bunit;
using MediaLib.Shared.Dto;
using MediaLib.Web.Client.Components.Assistant;
using Microsoft.AspNetCore.Components;
using Shouldly;
using Xunit;

public sealed class AssistantComponentsTests
{
    [Fact]
    public void BulleUtilisateurEchappeLeHtmlDuContenu()
    {
        using var contexte = new BunitContext();
        var entree = Entree("utilisateur", "<img src=x onerror=alert(1)>");

        var composant = contexte.Render<AssistantMessageBubble>(parametres => parametres
            .Add(p => p.Message, entree));

        composant.FindAll("img").Count.ShouldBe(0);
        composant.Markup.ShouldContain("&lt;img");
        composant.Find(".assistant-message__corps").TextContent.ShouldContain("<img");
    }

    [Fact]
    public void BulleAssistantNeTransformePasUnMarqueurInconnuEnCitation()
    {
        using var contexte = new BunitContext();
        var entree = Entree("assistant", "Voir [S9].");

        var composant = contexte.Render<AssistantMessageBubble>(parametres => parametres
            .Add(p => p.Message, entree));

        composant.FindAll(".assistant-inline-citation").Count.ShouldBe(0);
        composant.FindAll("a").Count.ShouldBe(0);
        composant.Find(".assistant-markdown").TextContent.ShouldContain("[S9]");
    }

    [Fact]
    public void BulleAssistantMetEnEvidenceUnMarqueurConnuSansLienAutomatique()
    {
        using var contexte = new BunitContext();
        var citation = new AssistantCitationDto("S1", "livre", "Dune", "/livres/1", "Extrait");
        var entree = Entree("assistant", "Voir [S1].") with { Citations = [citation] };

        var composant = contexte.Render<AssistantMessageBubble>(parametres => parametres
            .Add(p => p.Message, entree));

        var marqueur = composant.Find(".assistant-inline-citation");
        marqueur.TextContent.ShouldBe("[S1]");
        marqueur.GetAttribute("title").ShouldBe("Dune");
        composant.FindAll(".assistant-markdown a").Count.ShouldBe(0);
    }

    [Fact]
    public void CarteCitationLieUneRouteDeLivreExistante()
    {
        using var contexte = new BunitContext();
        var citation = new AssistantCitationDto("S1", "livre", "Dune", "/livres/7", "Extrait");

        var composant = contexte.Render<AssistantCitationCard>(parametres => parametres
            .Add(p => p.Citation, citation));

        var lien = composant.Find("a");
        lien.GetAttribute("href").ShouldBe("/livres/7");
        lien.GetAttribute("target").ShouldBeNull();
    }

    [Fact]
    public void CarteCitationNeLiePasUneRouteInexistante()
    {
        using var contexte = new BunitContext();
        var citation = new AssistantCitationDto("P1", "auteur", "Frank Herbert", "/auteurs/3", "Extrait");

        var composant = contexte.Render<AssistantCitationCard>(parametres => parametres
            .Add(p => p.Citation, citation));

        composant.FindAll("a").Count.ShouldBe(0);
        composant.Markup.ShouldContain("Frank Herbert");
    }

    [Fact]
    public void CarteCitationExterneOuvreSansDonnerAccesAuDocument()
    {
        using var contexte = new BunitContext();
        var citation = new AssistantCitationDto("S1", "livre", "Notice externe", "https://exemple.test/notice", "Extrait");

        var composant = contexte.Render<AssistantCitationCard>(parametres => parametres
            .Add(p => p.Citation, citation));

        var lien = composant.Find("a");
        lien.GetAttribute("target").ShouldBe("_blank");
        lien.GetAttribute("rel").ShouldBe("noopener noreferrer");
    }

    [Fact]
    public void EtatErreurProposeUneRepriseManuelle()
    {
        using var contexte = new BunitContext();
        var repris = false;

        var composant = contexte.Render<AssistantErrorState>(parametres => parametres
            .Add(p => p.Erreur, new AssistantUiError("Service indisponible.", ReprisePossible: true))
            .Add(p => p.OnRetry, () => repris = true));

        composant.Find("[role='alert']").TextContent.ShouldContain("Service indisponible.");
        composant.Find("button.btn-primary").Click();

        repris.ShouldBeTrue();
    }

    [Fact]
    public void EtatErreur401ProposeUnLienDeReconnexion()
    {
        using var contexte = new BunitContext();

        var composant = contexte.Render<AssistantErrorState>(parametres => parametres
            .Add(p => p.Erreur, new AssistantUiError(
                "Session expirée.",
                ActionLibelle: "Se reconnecter",
                ActionUrl: "/connexion?returnUrl=%2Fassistant")));

        var lien = composant.Find("a.btn");
        lien.GetAttribute("href").ShouldBe("/connexion?returnUrl=%2Fassistant");
        lien.TextContent.ShouldBe("Se reconnecter");
    }

    [Fact]
    public void SuggestionsPersonnellesUniquementApresAuthentification()
    {
        using var contexte = new BunitContext();

        var anonyme = contexte.Render<AssistantSuggestedQuestions>(parametres => parametres
            .Add(p => p.Authenticated, false));
        anonyme.Markup.ShouldNotContain("mes emprunts");

        var authentifie = contexte.Render<AssistantSuggestedQuestions>(parametres => parametres
            .Add(p => p.Authenticated, true));
        authentifie.Markup.ShouldContain("mes emprunts");
        authentifie.Markup.ShouldNotContain("Administration");

        var admin = contexte.Render<AssistantSuggestedQuestions>(parametres => parametres
            .Add(p => p.Authenticated, true)
            .Add(p => p.EstAdmin, true));
        admin.Markup.ShouldContain("Administration");
    }

    [Fact]
    public void SuggestionChoisieRemonteLaQuestion()
    {
        using var contexte = new BunitContext();
        string? question = null;

        var composant = contexte.Render<AssistantSuggestedQuestions>(parametres => parametres
            .Add(p => p.Authenticated, false)
            .Add(p => p.OnSelect, valeur => question = valeur));

        composant.FindAll(".assistant-suggestion")[0].Click();

        question.ShouldNotBeNullOrWhiteSpace();
        question.ShouldBe("Quels livres de science-fiction sont disponibles ?");
    }

    [Fact]
    public void ListeConversationsDemandeConfirmationAvantSuppression()
    {
        using var contexte = new BunitContext();
        var conversation = new AssistantConversationResume(
            Guid.NewGuid(),
            "Dune et science-fiction",
            DateTimeOffset.Now,
            3);
        AssistantConversationResume? supprimee = null;

        var composant = contexte.Render<AssistantConversationList>(parametres => parametres
            .Add(p => p.Conversations, [conversation])
            .Add(p => p.SelectedId, conversation.Id)
            .Add(p => p.OnDeleteRequested, valeur => supprimee = valeur));

        composant.Find(".assistant-conversation-select").GetAttribute("aria-current").ShouldBe("true");
        composant.Find(".assistant-conversation-suppr").Click();

        supprimee.ShouldBe(conversation);
        composant.Find(".assistant-conversation-item").ShouldNotBeNull();
    }

    [Fact]
    public void ListeConversationsRemonteLaSelection()
    {
        using var contexte = new BunitContext();
        var conversation = new AssistantConversationResume(
            Guid.NewGuid(),
            "Dune",
            DateTimeOffset.Now,
            1);
        Guid? selection = null;

        var composant = contexte.Render<AssistantConversationList>(parametres => parametres
            .Add(p => p.Conversations, [conversation])
            .Add(p => p.OnSelect, valeur => selection = valeur));

        composant.Find(".assistant-conversation-select").Click();

        selection.ShouldBe(conversation.Id);
    }

    [Fact]
    public void ZoneDeQuestionExposeLeCompteurEtLaLimite()
    {
        using var contexte = new BunitContext();
        contexte.JSInterop.Mode = JSRuntimeMode.Loose;
        contexte.SetRendererInfo(new RendererInfo("Server", true));

        var composant = contexte.Render<AssistantQuestionInput>(parametres => parametres
            .Add(p => p.Value, "Bonjour"));

        var zone = composant.Find("textarea");
        zone.GetAttribute("maxlength").ShouldBe("2000");
        composant.Find(".assistant-input__compteur").TextContent.Trim().ShouldBe("7 / 2000");
        composant.Find("button[type='submit']").HasAttribute("disabled").ShouldBeFalse();
    }

    [Fact]
    public void ZoneDeQuestionRefuseUneSaisieTropCourte()
    {
        using var contexte = new BunitContext();
        contexte.JSInterop.Mode = JSRuntimeMode.Loose;
        contexte.SetRendererInfo(new RendererInfo("Server", true));

        var composant = contexte.Render<AssistantQuestionInput>(parametres => parametres
            .Add(p => p.Value, "a"));

        composant.Find("button[type='submit']").HasAttribute("disabled").ShouldBeTrue();
    }

    [Fact]
    public void ZoneDeQuestionRemonteLaSaisie()
    {
        using var contexte = new BunitContext();
        contexte.JSInterop.Mode = JSRuntimeMode.Loose;
        contexte.SetRendererInfo(new RendererInfo("Server", true));
        string? saisie = null;

        var composant = contexte.Render<AssistantQuestionInput>(parametres => parametres
            .Add(p => p.Value, string.Empty)
            .Add(p => p.ValueChanged, valeur => saisie = valeur));

        composant.Find("textarea").Input("Une question");

        saisie.ShouldBe("Une question");
    }

    [Fact]
    public void IndicateurDeChargementEstUnStatutNomme()
    {
        using var contexte = new BunitContext();

        var composant = contexte.Render<AssistantLoadingIndicator>(parametres => parametres
            .Add(p => p.Label, "Recherche en cours…"));

        var statut = composant.Find("[role='status']");
        statut.TextContent.ShouldContain("Recherche en cours…");
        statut.GetAttribute("aria-live").ShouldBe("polite");
    }

    [Fact]
    public void FenetreDeConversationExposeLeFilEtLEtatVide()
    {
        using var contexte = new BunitContext();
        contexte.JSInterop.Mode = JSRuntimeMode.Loose;
        contexte.SetRendererInfo(new RendererInfo("Server", isInteractive: true));

        var composant = contexte.Render<AssistantChatWindow>();

        composant.Find(".assistant-thread").GetAttribute("role").ShouldBe("log");
        composant.Find(".assistant-thread").GetAttribute("aria-live").ShouldBe("polite");
        composant.Find(".assistant-suggestions").TextContent.ShouldContain("Catalogue");
    }

    private static AssistantChatEntry Entree(string role, string contenu) =>
        new(
            Guid.NewGuid(),
            null,
            role,
            contenu,
            DateTimeOffset.Now,
            [],
            []);
}
