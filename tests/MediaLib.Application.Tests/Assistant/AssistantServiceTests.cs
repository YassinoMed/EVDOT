namespace MediaLib.Application.Tests.Assistant;

using MediaLib.Application.Exceptions;
using MediaLib.Application.Services;
using MediaLib.Application.Tests.Fakes;
using MediaLib.Domain.Entities;
using MediaLib.Shared.Dto;
using Shouldly;
using Xunit;

public sealed class AssistantServiceTests
{
    private readonly FakeAssistantConversations _conversations = new();
    private readonly FakeAssistantIndex _index = new();
    private readonly FakeAssistantContextBuilder _contexte = new();
    private readonly FakeEmbeddings _embeddings = new();
    private readonly FakeChat _chat = new();
    private readonly FakeAssistantReports _signalements = new();
    private readonly FakeAuditWriter _audit = new();
    private readonly FakeClock _horloge = new(DonneesEssai.Maintenant);

    private AssistantService CreerService()
    {
        return new AssistantService(
            _conversations,
            _index,
            _contexte,
            _embeddings,
            _chat,
            _signalements,
            _audit,
            _horloge,
            AssistantEssai.Options());
    }

    [Fact]
    public async Task DemanderAsyncCreeUneConversationEtPersisteQuestionEtReponse()
    {
        _index.Chunks.Add(AssistantEssai.Chunk(Guid.NewGuid(), "Dune", "Dune, roman de science-fiction.", sourceId: "12"));
        var service = CreerService();

        var resultat = await service.DemanderAsync(
            "membre-1", estAdmin: false, null, new AssistantQuestion { Message = "Parle-moi de Dune." });

        resultat.EstSucces.ShouldBeTrue();
        _conversations.Conversations.ShouldHaveSingleItem();
        _conversations.Messages.Count.ShouldBe(2);
        _conversations.Messages.ShouldContain(m => m.Role == RoleAssistantMessage.Utilisateur);
        _conversations.Messages.ShouldContain(m => m.Role == RoleAssistantMessage.Assistant);
        _conversations.Citations.ShouldNotBeEmpty();
        _conversations.Citations[0].SourceId.ShouldBe("12");
        resultat.Valeur!.Sources.ShouldContain(s => s.Id == "S1");
        resultat.Valeur.Citations.ShouldContain(c => c.SourceId == "12");
        _audit.Entrees.ShouldContain(e => e.Action == "assistant-question");
    }

    [Fact]
    public async Task DemanderAsyncRattacheALaConversationExistanteDuProprietaire()
    {
        var service = CreerService();
        var premiere = await service.DemanderAsync(
            "membre-1", false, null, new AssistantQuestion { Message = "Première question." });

        var seconde = await service.DemanderAsync(
            "membre-1",
            false,
            null,
            new AssistantQuestion { Message = "Deuxième question.", ConversationId = premiere.Valeur!.ConversationId });

        seconde.EstSucces.ShouldBeTrue();
        _conversations.Conversations.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task DemanderAsyncRefuseLaConversationDunAutreUtilisateur()
    {
        var service = CreerService();
        var conversation = new AssistantConversation(Guid.Empty, "autre", "Privée", DonneesEssai.Maintenant);
        await _conversations.AjouterConversationAsync(conversation);

        var resultat = await service.DemanderAsync(
            "membre-1",
            false,
            null,
            new AssistantQuestion { Message = "Question intrusive.", ConversationId = conversation.Id });

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("assistant-conversation-introuvable");
        _conversations.Messages.ShouldBeEmpty();
    }

    [Fact]
    public async Task DemanderAsyncFiltreLesCitationsInvalidesDuFournisseur()
    {
        _index.Chunks.Add(AssistantEssai.Chunk(Guid.NewGuid(), "Dune", "Contenu Dune.", sourceId: "12"));
        _chat.Reponse = "Invention sans source [S7] mais source réelle [S1].";
        var service = CreerService();

        var resultat = await service.DemanderAsync(
            "membre-1", false, null, new AssistantQuestion { Message = "Parle-moi de Dune." });

        resultat.EstSucces.ShouldBeTrue();
        resultat.Valeur!.Reponse.ShouldNotContain("[S7]");
        resultat.Valeur.Reponse.ShouldContain("[S1]");
        resultat.Valeur.Citations.ShouldHaveSingleItem();
        resultat.Valeur.Citations[0].SourceId.ShouldBe("12");
    }

    [Fact]
    public async Task DemanderAsyncDegradeEnRechercheLexicaleSiEmbeddingIndisponible()
    {
        _index.Chunks.Add(AssistantEssai.Chunk(Guid.NewGuid(), "Dune", "Dune, roman culte.", sourceId: "1"));
        _embeddings.Lever = true;
        var service = CreerService();

        var resultat = await service.DemanderAsync(
            "membre-1", false, null, new AssistantQuestion { Message = "Dune ?" });

        resultat.EstSucces.ShouldBeTrue();
        resultat.Valeur!.Sources.ShouldContain(s => s.Type == "livre");
    }

    [Fact]
    public async Task DemanderAsyncPropageLechecFournisseur()
    {
        var service = CreerService();
        _chat.Lever = true;

        // En production, le routeur traduit ce cas en AssistantUnavailableException (HTTP 503).
        await Should.ThrowAsync<AssistantProviderException>(() =>
            service.DemanderAsync("membre-1", false, null, new AssistantQuestion { Message = "Question." }));
    }

    [Fact]
    public async Task DemanderAsyncInjecteLeContextePersonnelEtLesAgregatsAdmin()
    {
        var service = CreerService();

        await service.DemanderAsync("membre-1", estAdmin: true, null, new AssistantQuestion { Message = "Un mot sur mes stats." });

        var systeme = _chat.Requêtes[0].Messages[0];
        systeme.Role.ShouldBe("system");
        var messageUtilisateur = _chat.Requêtes[0].Messages[^1];
        messageUtilisateur.Contenu.ShouldContain("[P1]");
        messageUtilisateur.Contenu.ShouldContain("[A1]");
        messageUtilisateur.Contenu.ShouldContain("membre-1");
    }

    [Fact]
    public async Task DemanderAsyncTransmetLesLivresRetenusPourVerificationLiveEnBase()
    {
        // Règle « RAG live » : les fragments « livre » retenus par l'index sont revérifiés
        // en direct dans la base (section [D1]) ; les autres types (auteur, categorie) non.
        _index.Chunks.Add(AssistantEssai.Chunk(Guid.NewGuid(), "Dune", "Dune, roman de science-fiction.", sourceId: "12"));
        _index.Chunks.Add(AssistantEssai.Chunk(
            Guid.NewGuid(), "Frank Herbert", "Frank Herbert.", typeSource: "auteur", sourceId: "34"));
        var service = CreerService();

        var resultat = await service.DemanderAsync(
            "membre-1", estAdmin: false, null, new AssistantQuestion { Message = "Parle-moi de Dune." });

        resultat.EstSucces.ShouldBeTrue();
        _contexte.LivresMentionnes.ShouldBe([12], ignoreOrder: false);
    }

    [Fact]
    public async Task DemanderAsyncRefuseUneQuestionVideOuTropLongue()
    {
        var service = CreerService();

        var vide = await service.DemanderAsync("membre-1", false, null, new AssistantQuestion { Message = "   " });
        var tropLongue = await service.DemanderAsync(
            "membre-1", false, null, new AssistantQuestion { Message = new string('a', 2001) });

        vide.EstSucces.ShouldBeFalse();
        tropLongue.EstSucces.ShouldBeFalse();
        tropLongue.Erreur!.Code.ShouldBe("assistant-requete-invalide");
        _chat.Requêtes.ShouldBeEmpty();
    }

    [Fact]
    public async Task MesConversationsAsyncNeRetourneQueLesConversationsDuDemandeur()
    {
        var service = CreerService();
        await _conversations.AjouterConversationAsync(new AssistantConversation(Guid.Empty, "membre-1", "Mienne", DonneesEssai.Maintenant));
        await _conversations.AjouterConversationAsync(new AssistantConversation(Guid.Empty, "autre", "Pas à moi", DonneesEssai.Maintenant));

        var resultat = await service.MesConversationsAsync("membre-1", 1, 20);

        resultat.EstSucces.ShouldBeTrue();
        resultat.Valeur!.Items.ShouldHaveSingleItem();
        resultat.Valeur.Items[0].Titre.ShouldBe("Mienne");
    }

    [Fact]
    public async Task SupprimerConversationAsyncRespecteLaPropriete()
    {
        var service = CreerService();
        var conversation = new AssistantConversation(Guid.Empty, "membre-1", "Mienne", DonneesEssai.Maintenant);
        await _conversations.AjouterConversationAsync(conversation);

        var etrangere = await service.SupprimerConversationAsync("autre", conversation.Id);
        var legitime = await service.SupprimerConversationAsync("membre-1", conversation.Id);

        etrangere.EstSucces.ShouldBeFalse();
        legitime.EstSucces.ShouldBeTrue();
        _conversations.Conversations.ShouldBeEmpty();
    }

    [Fact]
    public async Task SignalerAsyncNaccepteQueLesMessagesDeSaPropreConversation()
    {
        var service = CreerService();
        var conversation = new AssistantConversation(Guid.Empty, "membre-1", "Mienne", DonneesEssai.Maintenant);
        await _conversations.AjouterConversationAsync(conversation);
        var message = new AssistantMessage(
            Guid.Empty, conversation.Id, RoleAssistantMessage.Assistant, "Contenu technique secret.", DonneesEssai.Maintenant);
        await _conversations.AjouterMessageAsync(message, []);

        var etranger = await service.SignalerAsync(
            "autre", message.Id, new SignalementAssistantRequest { Motif = "Réponse inexacte." });
        var legitime = await service.SignalerAsync(
            "membre-1", message.Id, new SignalementAssistantRequest { Motif = "Réponse inexacte." });

        etranger.EstSucces.ShouldBeFalse();
        legitime.EstSucces.ShouldBeTrue();
        _signalements.Signalements.ShouldHaveSingleItem();
        _signalements.Signalements[0].Motif.ShouldNotContain("Contenu technique");
    }
}
