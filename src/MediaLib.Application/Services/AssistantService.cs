namespace MediaLib.Application.Services;

using System.Diagnostics;
using System.Globalization;
using System.Text;
using MediaLib.Application.Assistant;
using MediaLib.Application.Exceptions;
using MediaLib.Application.Ports;
using MediaLib.Domain;
using MediaLib.Domain.Entities;
using MediaLib.Shared.Dto;

/// <summary>
/// Orchestration RAG : contexte personnel/admin dynamique + recherche hybride
/// sur l'index public + génération avec citations validées. Aucune donnée
/// d'un autre utilisateur ne peut entrer dans le prompt.
/// </summary>
public sealed class AssistantService(
    IAssistantConversationStore conversations,
    IAssistantIndexStore index,
    IAssistantContextBuilder contexte,
    IEmbeddingProvider embeddings,
    IChatCompletionProvider chat,
    IAssistantReportStore signalements,
    IAuditWriter audit,
    IClock horloge,
    AssistantOptions options) : IAssistantService
{
    private const int MessagesMaxParConversation = 200;

    public async Task<Resultat<AssistantReponse>> DemanderAsync(
        string utilisateurId,
        bool estAdmin,
        string? adresseIp,
        AssistantQuestion question,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(question);

        if (!options.Active)
        {
            throw new AssistantUnavailableException();
        }

        var texte = NettoyerQuestion(question.Message);
        if (texte.Length < 2 || texte.Length > options.MaxQuestionLength)
        {
            return ErreursMetier.AssistantQuestionInvalide;
        }

        var maintenant = horloge.UtcNow;
        var envoyes = await conversations
            .CompterMessagesUtilisateurAsync(utilisateurId, maintenant.AddDays(-1), ct)
            .ConfigureAwait(false);
        if (envoyes >= options.MaxMessagesParJour)
        {
            return ErreursMetier.AssistantQuotaJournalier;
        }

        AssistantConversation conversation;
        if (question.ConversationId is { } conversationId)
        {
            var existante = await conversations.TrouverConversationAsync(conversationId, ct).ConfigureAwait(false);
            if (existante is null || !existante.AppartientA(utilisateurId))
            {
                return ErreursMetier.AssistantConversationIntrouvable;
            }

            conversation = existante;
        }
        else
        {
            var total = await conversations.CompterConversationsAsync(utilisateurId, ct).ConfigureAwait(false);
            if (total >= options.MaxConversations)
            {
                return ErreursMetier.AssistantLimiteConversations;
            }

            conversation = new AssistantConversation(Guid.Empty, utilisateurId, texte, maintenant);
            await conversations.AjouterConversationAsync(conversation, ct).ConfigureAwait(false);
        }

        var historique = await conversations
            .MessagesAsync(conversation.Id, options.HistoriqueMessages, ct)
            .ConfigureAwait(false);
        var vecteur = await VecteurRequeteAsync(texte, ct).ConfigureAwait(false);
        var candidats = await index.ListerActifsAsync(options.MaxChunksEnMemoire, ct).ConfigureAwait(false);
        var retenus = AssistantRetriever.Noter(candidats, vecteur, texte, options.MaxContextChunks);
        // Les livres cités par l'index sont revérifiés EN DIRECT dans la base (section [D1]) :
        // l'index n'est qu'un instantané, le stock est la source de vérité vivante.
        var livresMentionnes = ExtraireIdsLivres(retenus);
        var sections = await contexte.ConstruireAsync(utilisateurId, estAdmin, livresMentionnes, ct).ConfigureAwait(false);

        var sources = ConstruireSources(retenus, sections);
        var contexteTexte = AssistantPrompts.FormaterContexte(sources.Select(s => s.Source).ToList());
        var nonce = AssistantPrompts.Nonce();

        var messages = new List<ChatMessage>
        {
            new("system", AssistantPrompts.Systeme(estAdmin, nonce)),
        };
        foreach (var precedent in historique)
        {
            messages.Add(new ChatMessage(
                precedent.Role == RoleAssistantMessage.Assistant ? "assistant" : "user",
                precedent.Contenu));
        }

        messages.Add(new ChatMessage(
            "user",
            AssistantPrompts.ConstruireMessageUtilisateur(contexteTexte, texte, nonce)));

        var debut = Stopwatch.GetTimestamp();
        var reponse = await chat
            .CompleterAsync(new ChatCompletionRequest(messages, options.Temperature, options.MaxJetonsSortie), ct)
            .ConfigureAwait(false);
        var latenceMs = (int)Stopwatch.GetElapsedTime(debut).TotalMilliseconds;

        var idsValides = sources.Select(s => s.Id).ToList();
        var contenu = AssistantPrompts.NettoyerReponse(reponse.Contenu, idsValides, options.MaxReponseLength);
        var idsCites = AssistantPrompts.ExtraireCitations(contenu);

        var messageUtilisateur = new AssistantMessage(
            Guid.Empty, conversation.Id, RoleAssistantMessage.Utilisateur, texte, maintenant);
        var messageAssistant = new AssistantMessage(
            Guid.Empty,
            conversation.Id,
            RoleAssistantMessage.Assistant,
            contenu,
            horloge.UtcNow,
            reponse.Fournisseur,
            reponse.Modele,
            reponse.JetonsEntree,
            reponse.JetonsSortie,
            latenceMs);

        var citations = sources
            .Where(s => idsCites.Contains(s.Id))
            .Select(s => new AssistantCitation(
                Guid.Empty,
                messageAssistant.Id,
                s.ChunkId,
                s.Source.Type,
                s.Source.SourceId,
                s.Source.Titre,
                s.Source.Url,
                s.Source.Extrait,
                s.Score))
            .ToList();

        await conversations.AjouterMessageAsync(messageUtilisateur, [], ct).ConfigureAwait(false);
        conversation.Toucher(horloge.UtcNow);
        await conversations.AjouterMessageAsync(messageAssistant, citations, ct).ConfigureAwait(false);

        await audit
            .EnregistrerAsync(
                utilisateurId,
                "assistant-question",
                "AssistantConversation",
                conversation.Id.ToString(),
                null,
                adresseIp,
                ct)
            .ConfigureAwait(false);

        var citationsDto = citations
            .Select(c => new AssistantCitationDto(c.SourceId, c.TypeSource, c.Titre, c.Url, c.Extrait))
            .ToList();

        return Resultat<AssistantReponse>.Succes(new AssistantReponse(
            conversation.Id,
            messageAssistant.Id,
            contenu,
            reponse.Fournisseur,
            sources.Select(s => s.Source).ToList(),
            citationsDto,
            horloge.UtcNow,
            reponse.Modele,
            reponse.JetonsEntree,
            reponse.JetonsSortie,
            latenceMs));
    }

    public async Task<Resultat<PagedResult<AssistantConversationResume>>> MesConversationsAsync(
        string utilisateurId,
        int page,
        int taille,
        CancellationToken ct = default)
    {
        if (page < 1 || taille is < 1 or > 100)
        {
            return ErreursMetier.ParametreInvalide;
        }

        return Resultat<PagedResult<AssistantConversationResume>>.Succes(
            await conversations.ConversationsAsync(utilisateurId, page, taille, ct).ConfigureAwait(false));
    }

    public async Task<Resultat<AssistantConversationDetail>> ObtenirConversationAsync(
        string utilisateurId,
        Guid id,
        CancellationToken ct = default)
    {
        var conversation = await conversations.TrouverConversationAsync(id, ct).ConfigureAwait(false);
        if (conversation is null || !conversation.AppartientA(utilisateurId))
        {
            return ErreursMetier.AssistantConversationIntrouvable;
        }

        var messages = await conversations
            .MessagesAsync(conversation.Id, MessagesMaxParConversation, ct)
            .ConfigureAwait(false);
        var citations = await conversations
            .CitationsAsync(messages.Select(m => m.Id).ToList(), ct)
            .ConfigureAwait(false);
        var citationsParMessage = citations
            .GroupBy(c => c.MessageId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var messagesDto = messages
            .Select(m => new AssistantMessageDto(
                m.Id,
                m.Role == RoleAssistantMessage.Assistant ? "assistant" : "utilisateur",
                m.Contenu,
                m.CreeLe,
                citationsParMessage
                    .GetValueOrDefault(m.Id, [])
                    .Select(c => new AssistantCitationDto(c.SourceId, c.TypeSource, c.Titre, c.Url, c.Extrait))
                    .ToList(),
                m.Fournisseur,
                m.Modele,
                m.JetonsEntree,
                m.JetonsSortie,
                m.LatenceMs))
            .ToList();

        return Resultat<AssistantConversationDetail>.Succes(new AssistantConversationDetail(
            conversation.Id,
            conversation.Titre,
            conversation.CreeLe,
            conversation.MisAJourLe,
            messagesDto));
    }

    public async Task<Resultat<bool>> SupprimerConversationAsync(
        string utilisateurId,
        Guid id,
        CancellationToken ct = default)
    {
        var conversation = await conversations.TrouverConversationAsync(id, ct).ConfigureAwait(false);
        if (conversation is null || !conversation.AppartientA(utilisateurId))
        {
            return ErreursMetier.AssistantConversationIntrouvable;
        }

        await conversations.SupprimerConversationAsync(conversation, ct).ConfigureAwait(false);
        await audit
            .EnregistrerAsync(
                utilisateurId,
                "assistant-conversation-supprimee",
                "AssistantConversation",
                id.ToString(),
                null,
                null,
                ct)
            .ConfigureAwait(false);
        return Resultat<bool>.Succes(true);
    }

    public async Task<Resultat<bool>> SignalerAsync(
        string utilisateurId,
        Guid messageId,
        SignalementAssistantRequest demande,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(demande);

        var message = await conversations.TrouverMessageAsync(messageId, ct).ConfigureAwait(false);
        if (message is null)
        {
            return ErreursMetier.AssistantMessageIntrouvable;
        }

        var conversation = await conversations
            .TrouverConversationAsync(message.ConversationId, ct)
            .ConfigureAwait(false);
        if (conversation is null || !conversation.AppartientA(utilisateurId))
        {
            // Ne pas divulguer l'existence d'un message étranger.
            return ErreursMetier.AssistantMessageIntrouvable;
        }

        var motif = AssistantPrompts.Extraire(demande.Motif, AssistantReport.MotifLongueurMax);
        if (motif.Length < 5)
        {
            return ErreursMetier.AssistantQuestionInvalide;
        }

        var signalement = new AssistantReport(
            Guid.Empty, conversation.Id, messageId, utilisateurId, motif, horloge.UtcNow);
        await signalements.AjouterAsync(signalement, ct).ConfigureAwait(false);
        await audit
            .EnregistrerAsync(
                utilisateurId,
                "assistant-signalement",
                "AssistantReport",
                signalement.Id.ToString(),
                null,
                null,
                ct)
            .ConfigureAwait(false);
        return Resultat<bool>.Succes(true);
    }

    /// <summary>Ids des fragments « livre » retenus par la recherche hybride, dédupliqués, dans l'ordre des scores.</summary>
    private static List<int> ExtraireIdsLivres(IReadOnlyList<AssistantChunkScore> retenus)
    {
        var ids = new List<int>(retenus.Count);
        foreach (var retenu in retenus)
        {
            if (string.Equals(retenu.Chunk.TypeSource, "livre", StringComparison.OrdinalIgnoreCase)
                && int.TryParse(retenu.Chunk.SourceId, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id)
                && !ids.Contains(id))
            {
                ids.Add(id);
            }
        }

        return ids;
    }

    private async Task<float[]?> VecteurRequeteAsync(string texte, CancellationToken ct)
    {
        try
        {
            var vecteurs = await embeddings
                .GenererAsync([texte], EmbeddingUsage.Requete, ct)
                .ConfigureAwait(false);
            return vecteurs.Count > 0 ? vecteurs[0] : null;
        }
        catch (AssistantProviderException)
        {
            // Dégradation maîtrisée : la recherche continue en mode lexical.
            return null;
        }
    }

    private static List<SourceAssistant> ConstruireSources(
        IReadOnlyList<AssistantChunkScore> retenus,
        AssistantContext sections)
    {
        var sources = new List<SourceAssistant>(retenus.Count + sections.Sections.Count);
        var numero = 1;
        foreach (var retenu in retenus)
        {
            var chunk = retenu.Chunk;
            sources.Add(new SourceAssistant(
                $"S{numero}",
                new AssistantSourceDto(
                    $"S{numero}",
                    chunk.TypeSource,
                    chunk.SourceId,
                    chunk.Titre,
                    chunk.Url,
                    AssistantPrompts.Extraire(chunk.Contenu, 200)),
                chunk.Id,
                retenu.Score));
            numero++;
        }

        foreach (var section in sections.Sections)
        {
            var type = section.Id[0] switch
            {
                'P' => "donnees-personnelles",
                'A' => "donnees-admin",
                'D' => "donnees-live-catalogue",
                _ => "contexte",
            };
            sources.Add(new SourceAssistant(
                section.Id,
                new AssistantSourceDto(
                    section.Id,
                    type,
                    section.Titre,
                    section.Titre,
                    null,
                    AssistantPrompts.Extraire(section.Contenu, 200)),
                null,
                0));
        }

        return sources;
    }

    private static string NettoyerQuestion(string valeur)
    {
        var builder = new StringBuilder(valeur.Length);
        foreach (var caractere in valeur)
        {
            if (char.IsControl(caractere) && caractere is not ('\n' or '\t'))
            {
                continue;
            }

            builder.Append(caractere);
        }

        return builder.ToString().Trim();
    }

    private sealed record SourceAssistant(string Id, AssistantSourceDto Source, Guid? ChunkId, double Score);
}
