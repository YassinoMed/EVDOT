namespace MediaLib.Web.Client.Pages;

using System.Net;
using MediaLib.Shared.Constants;
using MediaLib.Shared.Dto;
using MediaLib.Web.Client.Api;
using MediaLib.Web.Client.Components.Assistant;
using Microsoft.AspNetCore.Components.Authorization;

/// <summary>
/// Page membre de l'assistant : orchestre les appels, l'état de conversation et
/// les reprises explicites. Aucune logique métier RAG n'est dupliquée ici.
/// </summary>
public partial class Assistant : IDisposable
{
    private const int TailleListeConversations = 50;
    private const int LongueurMinQuestion = 2;
    private const int LongueurMaxQuestion = 2000;

    private readonly List<AssistantConversationResume> _conversations = [];
    private readonly List<AssistantChatEntry> _messages = [];
    private readonly CancellationTokenSource _cts = new();

    private Guid? _conversationId;
    private string _question = string.Empty;
    private bool _envoi;
    private bool _chargementConversation;
    private bool _chargementConversations = true;
    private bool _authentifie;
    private bool _estAdmin;
    private AssistantUiError? _erreur;
    private string? _annonce;
    private AssistantConversationResume? _conversationASupprimer;
    private bool _suppressionEnCours;
    private AssistantChatEntry? _entreeEchouee;
    private Guid? _signalementMessageId;
    private bool _signalementEnCours;
    private bool _signalementEnvoye;
    private string? _signalementErreur;
    private int _generation;
    private bool _focusSaisie;
    private AssistantQuestionInput? _saisie;

    protected override async Task OnInitializedAsync()
    {
        var etat = await AuthenticationStateProvider.GetAuthenticationStateAsync();
        _authentifie = etat.User.Identity?.IsAuthenticated == true;
        _estAdmin = etat.User.IsInRole(Roles.Admin);
        await ChargerConversationsAsync();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_focusSaisie && _saisie is not null)
        {
            _focusSaisie = false;
            await _saisie.FocusAsync();
        }
    }

    private async Task ChargerConversationsAsync(bool silencieux = false)
    {
        if (!silencieux)
        {
            _chargementConversations = true;
        }

        try
        {
            var page = await AssistantApi.MesConversationsAsync(
                page: 1,
                taille: TailleListeConversations,
                _cts.Token);

            if (_cts.IsCancellationRequested)
            {
                return;
            }

            _conversations.Clear();
            _conversations.AddRange(page.Items);
        }
        catch (OperationCanceledException)
        {
            // Navigation ou disposition : aucune erreur à afficher.
        }
        catch (Exception exception) when (!silencieux)
        {
            _erreur ??= AssistantErrorMapper.Depuis(exception, "/assistant");
        }
        finally
        {
            if (!silencieux)
            {
                _chargementConversations = false;
                StateHasChanged();
            }
        }
    }

    private async Task ChoisirConversationAsync(Guid id)
    {
        if (_envoi)
        {
            return;
        }

        var generation = ++_generation;
        _conversationId = id;
        _messages.Clear();
        _erreur = null;
        _annonce = null;
        _entreeEchouee = null;
        _signalementMessageId = null;
        _signalementErreur = null;
        _signalementEnvoye = false;
        _chargementConversation = true;
        StateHasChanged();

        try
        {
            var detail = await AssistantApi.ObtenirConversationAsync(id, _cts.Token);
            if (generation != _generation || _cts.IsCancellationRequested)
            {
                return;
            }

            _messages.AddRange(detail.Messages.Select(DepuisMessage));
        }
        catch (OperationCanceledException)
        {
            // Navigation ou disposition.
        }
        catch (ApiException exception) when (exception.StatusCode == HttpStatusCode.NotFound)
        {
            if (generation != _generation)
            {
                return;
            }

            _conversations.RemoveAll(conversation => conversation.Id == id);
            _conversationId = null;
            _messages.Clear();
            _erreur = AssistantErrorMapper.Depuis(exception, "/assistant");
        }
        catch (Exception exception)
        {
            if (generation != _generation)
            {
                return;
            }

            _erreur = AssistantErrorMapper.Depuis(exception, "/assistant");
        }
        finally
        {
            if (generation == _generation)
            {
                _chargementConversation = false;
                StateHasChanged();
            }
        }
    }

    private Task NouvelleConversation()
    {
        if (_envoi)
        {
            return Task.CompletedTask;
        }

        _generation++;
        _conversationId = null;
        _messages.Clear();
        _erreur = null;
        _annonce = null;
        _entreeEchouee = null;
        _question = string.Empty;
        _signalementMessageId = null;
        _signalementErreur = null;
        _signalementEnvoye = false;
        _focusSaisie = true;
        return Task.CompletedTask;
    }

    private Task SurQuestionModifiee(string valeur)
    {
        _question = valeur;
        return Task.CompletedTask;
    }

    private Task ChoisirSuggestion(string question)
    {
        _question = question;
        _erreur = null;
        _annonce = null;
        _focusSaisie = true;
        return Task.CompletedTask;
    }

    private async Task EnvoyerAsync()
    {
        if (_envoi)
        {
            return;
        }

        var texte = _question.Trim();
        if (texte.Length is < LongueurMinQuestion or > LongueurMaxQuestion)
        {
            _erreur = new AssistantUiError(
                "Votre question doit contenir entre 2 et 2 000 caractères.",
                Code: "assistant-requete-invalide",
                Statut: 400);
            _focusSaisie = true;
            return;
        }

        var entree = new AssistantChatEntry(
            Guid.NewGuid(),
            null,
            "utilisateur",
            texte,
            DateTimeOffset.UtcNow,
            [],
            []);

        _messages.Add(entree);
        _question = string.Empty;
        _erreur = null;
        _annonce = null;
        await ExecuterEnvoiAsync(texte, entree);
    }

    private async Task ExecuterEnvoiAsync(string texte, AssistantChatEntry entree)
    {
        if (_envoi)
        {
            return;
        }

        _envoi = true;
        _erreur = null;
        RemplacerEntree(entree with { EnErreur = false });
        StateHasChanged();

        try
        {
            var reponse = await AssistantApi.PoserQuestionAsync(texte, _conversationId, _cts.Token);
            if (_cts.IsCancellationRequested)
            {
                return;
            }

            _conversationId = reponse.ConversationId;
            RemplacerEntree(entree with { EnErreur = false });
            _messages.Add(DepuisReponse(reponse));
            _entreeEchouee = null;
            _annonce = null;
            await ChargerConversationsAsync(silencieux: true);
        }
        catch (OperationCanceledException)
        {
            // Navigation ou disposition : le brouillon reste visible.
        }
        catch (Exception exception)
        {
            RemplacerEntree(entree with { EnErreur = true });
            _entreeEchouee = entree;
            _erreur = AssistantErrorMapper.Depuis(exception, "/assistant");
        }
        finally
        {
            _envoi = false;
            _focusSaisie = true;
            StateHasChanged();
        }
    }

    private async Task ReprendreEnvoiAsync(AssistantChatEntry entree)
    {
        if (_envoi || entree.EstAssistant)
        {
            return;
        }

        _erreur = null;
        await ChargerConversationsAsync(silencieux: true);
        await ExecuterEnvoiAsync(entree.Contenu, entree);
    }

    private async Task ReprendreDernierEnvoi()
    {
        if (_entreeEchouee is null)
        {
            return;
        }

        await ReprendreEnvoiAsync(_entreeEchouee);
    }

    private void FermerErreur() => _erreur = null;

    private void DemanderSuppression(AssistantConversationResume conversation)
    {
        if (_envoi || _suppressionEnCours)
        {
            return;
        }

        _conversationASupprimer = conversation;
    }

    private void AnnulerSuppression()
    {
        if (_suppressionEnCours)
        {
            return;
        }

        _conversationASupprimer = null;
    }

    private async Task ConfirmerSuppressionAsync()
    {
        if (_conversationASupprimer is not { } conversation || _suppressionEnCours)
        {
            return;
        }

        _suppressionEnCours = true;
        _erreur = null;
        StateHasChanged();

        try
        {
            await AssistantApi.SupprimerConversationAsync(conversation.Id, _cts.Token);
            RetirerConversation(conversation.Id);
            _annonce = "La conversation a été supprimée.";
        }
        catch (OperationCanceledException)
        {
            // Navigation ou disposition.
        }
        catch (ApiException exception) when (exception.StatusCode == HttpStatusCode.NotFound)
        {
            // Déjà supprimée ailleurs : le résultat attendu est atteint.
            RetirerConversation(conversation.Id);
            _annonce = "La conversation avait déjà été supprimée.";
        }
        catch (Exception exception)
        {
            _erreur = AssistantErrorMapper.Depuis(exception, "/assistant");
        }
        finally
        {
            _suppressionEnCours = false;
            _conversationASupprimer = null;
            StateHasChanged();
        }
    }

    private void RetirerConversation(Guid id)
    {
        _conversations.RemoveAll(conversation => conversation.Id == id);
        if (_conversationId == id)
        {
            _generation++;
            _conversationId = null;
            _messages.Clear();
            _signalementMessageId = null;
        }
    }

    private void OuvrirSignalement(Guid messageId)
    {
        _signalementMessageId = messageId;
        _signalementErreur = null;
        _signalementEnvoye = false;
    }

    private void AnnulerSignalement()
    {
        if (_signalementEnCours)
        {
            return;
        }

        _signalementMessageId = null;
        _signalementErreur = null;
        _signalementEnvoye = false;
    }

    private async Task EnvoyerSignalementAsync(string motif)
    {
        if (_signalementMessageId is not { } messageId || _signalementEnCours)
        {
            return;
        }

        var texte = motif.Trim();
        if (texte.Length is < 5 or > 500)
        {
            _signalementErreur = "Le motif doit contenir entre 5 et 500 caractères.";
            return;
        }

        _signalementEnCours = true;
        _signalementErreur = null;
        _signalementEnvoye = false;
        StateHasChanged();

        try
        {
            await AssistantApi.SignalerAsync(messageId, texte, _cts.Token);
            _signalementEnvoye = true;
        }
        catch (OperationCanceledException)
        {
            // Navigation ou disposition.
        }
        catch (Exception exception)
        {
            _signalementErreur = AssistantErrorMapper.Depuis(exception, "/assistant").Message;
        }
        finally
        {
            _signalementEnCours = false;
            StateHasChanged();
        }
    }

    private void RemplacerEntree(AssistantChatEntry entree)
    {
        var index = _messages.FindIndex(message => message.Cle == entree.Cle);
        if (index >= 0)
        {
            _messages[index] = entree;
        }
        else
        {
            _messages.Add(entree);
        }
    }

    private static AssistantChatEntry DepuisMessage(AssistantMessageDto message)
    {
        var cle = message.Id == Guid.Empty ? Guid.NewGuid() : message.Id;
        return new AssistantChatEntry(
            cle,
            message.Id == Guid.Empty ? null : message.Id,
            message.Role,
            message.Contenu,
            message.CreeLe,
            message.Citations,
            [],
            message.Fournisseur,
            message.Modele,
            message.JetonsEntree,
            message.JetonsSortie,
            message.LatenceMs);
    }

    private static AssistantChatEntry DepuisReponse(AssistantReponse reponse) =>
        new(
            reponse.MessageId,
            reponse.MessageId,
            "assistant",
            reponse.Reponse,
            reponse.CreeLe,
            reponse.Citations,
            reponse.Sources,
            reponse.Fournisseur,
            reponse.Modele,
            reponse.JetonsEntree,
            reponse.JetonsSortie,
            reponse.LatenceMs);

    public void Dispose()
    {
        _cts.Cancel();
        _cts.Dispose();
        GC.SuppressFinalize(this);
    }
}
