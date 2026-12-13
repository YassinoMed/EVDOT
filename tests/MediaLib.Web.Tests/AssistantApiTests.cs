namespace MediaLib.Web.Tests;

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MediaLib.Shared.Dto;
using MediaLib.Web.Client.Api;
using Shouldly;
using Xunit;

public sealed class AssistantApiTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task PoserQuestionEnvoieLeMessageEtLaConversationExistante()
    {
        var conversationId = Guid.NewGuid();
        var transport = new TransportEnregistreur(_ => ReponseJson(new AssistantReponse(
            conversationId,
            Guid.NewGuid(),
            "Réponse [S1].",
            "Local",
            [],
            [],
            DateTimeOffset.Now,
            "modele-test",
            12,
            34,
            56)));

        var api = new AssistantApi(transport);
        var reponse = await api.PoserQuestionAsync("Parle-moi de Dune.", conversationId);

        reponse.ConversationId.ShouldBe(conversationId);
        reponse.Modele.ShouldBe("modele-test");

        var requete = transport.Requetes.ShouldHaveSingleItem();
        requete.Methode.ShouldBe(HttpMethod.Post);
        requete.Chemin.ShouldBe("/api/assistant/messages");

        var corps = JsonSerializer.Deserialize<AssistantQuestion>(requete.Corps, JsonOptions);
        corps.ShouldNotBeNull();
        corps.Message.ShouldBe("Parle-moi de Dune.");
        corps.ConversationId.ShouldBe(conversationId);
    }

    [Fact]
    public async Task MesConversationsConstruitLaPaginationDemandee()
    {
        var transport = new TransportEnregistreur(_ => ReponseJson(
            new PagedResult<AssistantConversationResume>([], 2, 50, 0)));

        var api = new AssistantApi(transport);
        var page = await api.MesConversationsAsync(page: 2, taille: 50);

        page.Page.ShouldBe(2);
        page.Taille.ShouldBe(50);

        var requete = transport.Requetes.ShouldHaveSingleItem();
        requete.Methode.ShouldBe(HttpMethod.Get);
        requete.Chemin.ShouldBe("/api/assistant/conversations?page=2&taille=50");
        requete.Corps.ShouldBeEmpty();
    }

    [Fact]
    public async Task SupprimerConversationAccepteUneReponseSansContenu()
    {
        var id = Guid.NewGuid();
        var transport = new TransportEnregistreur(_ => new HttpResponseMessage(HttpStatusCode.NoContent));

        var api = new AssistantApi(transport);
        await api.SupprimerConversationAsync(id);

        var requete = transport.Requetes.ShouldHaveSingleItem();
        requete.Methode.ShouldBe(HttpMethod.Delete);
        requete.Chemin.ShouldBe($"/api/assistant/conversations/{id}");
    }

    [Fact]
    public async Task SignalerEnvoieLeMotifSansExposerDeDonneesSupplementaires()
    {
        var messageId = Guid.NewGuid();
        var transport = new TransportEnregistreur(_ => new HttpResponseMessage(HttpStatusCode.NoContent));

        var api = new AssistantApi(transport);
        await api.SignalerAsync(messageId, "Réponse inexacte sur la disponibilité.");

        var requete = transport.Requetes.ShouldHaveSingleItem();
        requete.Methode.ShouldBe(HttpMethod.Post);
        requete.Chemin.ShouldBe($"/api/assistant/messages/{messageId}/signaler");

        var corps = JsonSerializer.Deserialize<SignalementAssistantRequest>(requete.Corps, JsonOptions);
        corps.ShouldNotBeNull();
        corps.Motif.ShouldBe("Réponse inexacte sur la disponibilité.");
    }

    private static HttpResponseMessage ReponseJson<T>(T valeur) =>
        new(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(valeur, options: JsonOptions),
        };

    private sealed class TransportEnregistreur(Func<HttpRequestMessage, HttpResponseMessage> reponse)
        : IBffTransport
    {
        public List<RequeteEnregistree> Requetes { get; } = [];

        public async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);

            var corps = request.Content is null
                ? string.Empty
                : await request.Content.ReadAsStringAsync(cancellationToken);

            Requetes.Add(new RequeteEnregistree(
                request.Method,
                request.RequestUri?.OriginalString ?? string.Empty,
                corps));

            return reponse(request);
        }
    }

    private sealed record RequeteEnregistree(HttpMethod Methode, string Chemin, string Corps);
}
