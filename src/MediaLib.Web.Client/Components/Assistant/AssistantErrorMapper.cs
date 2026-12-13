using System.Net;
using System.Text.Json;
using MediaLib.Web.Client.Api;

namespace MediaLib.Web.Client.Components.Assistant;

/// <summary>
/// Traduit les exceptions du client API en messages utilisateur explicites.
/// Les détails des 5xx, les piles et les identifiants de trace ne sont jamais exposés.
/// </summary>
public static class AssistantErrorMapper
{
    public static AssistantUiError Depuis(Exception exception, string returnUrl = "/assistant")
    {
        ArgumentNullException.ThrowIfNull(exception);

        var actionConnexion = $"/connexion?returnUrl={Uri.EscapeDataString(returnUrl)}";

        return exception switch
        {
            ApiException api => DepuisApi(api, actionConnexion),
            JsonException => new AssistantUiError(
                "La réponse du service est invalide. Réessayez dans un instant.",
                ReprisePossible: true),
            HttpRequestException => new AssistantUiError(
                "Connexion interrompue. Vérifiez votre réseau puis réessayez.",
                ReprisePossible: true),
            TaskCanceledException => new AssistantUiError(
                "Le service met trop de temps à répondre. Réessayez dans un instant.",
                ReprisePossible: true),
            _ => new AssistantUiError(
                "La demande n'a pas pu aboutir. Réessayez dans un instant.",
                ReprisePossible: true),
        };
    }

    private static AssistantUiError DepuisApi(ApiException exception, string actionConnexion)
    {
        var statut = (int)exception.StatusCode;
        return exception.StatusCode switch
        {
            HttpStatusCode.BadRequest => new AssistantUiError(
                PremierMessageValidation(exception)
                    ?? exception.Detail
                    ?? "Votre question n'est pas valide (2 à 2 000 caractères).",
                exception.Code,
                statut),

            HttpStatusCode.Unauthorized => new AssistantUiError(
                "Votre session a expiré. Reconnectez-vous pour continuer.",
                exception.Code,
                statut,
                "Se reconnecter",
                actionConnexion),

            HttpStatusCode.Forbidden => new AssistantUiError(
                "Vous n'avez pas accès à cette fonction.",
                exception.Code,
                statut),

            HttpStatusCode.NotFound => exception.Code switch
            {
                "assistant-conversation-introuvable" => new AssistantUiError(
                    "Cette conversation n'existe plus. Elle a été retirée de votre historique.",
                    exception.Code,
                    statut),
                "assistant-message-introuvable" => new AssistantUiError(
                    "Cette réponse n'existe plus. Le signalement ne peut pas être envoyé.",
                    exception.Code,
                    statut),
                _ => new AssistantUiError(
                    "La ressource demandée est introuvable.",
                    exception.Code,
                    statut),
            },

            HttpStatusCode.Conflict => exception.Code switch
            {
                "assistant-limite-conversations" => new AssistantUiError(
                    "Vous avez atteint la limite de 50 conversations. Supprimez une conversation avant de continuer.",
                    exception.Code,
                    statut),
                "assistant-signalement-deja-traite" => new AssistantUiError(
                    "Ce signalement a déjà été traité.",
                    exception.Code,
                    statut),
                _ => new AssistantUiError(
                    exception.Detail ?? "L'opération est en conflit avec l'état actuel. Rechargez puis réessayez.",
                    exception.Code,
                    statut),
            },

            HttpStatusCode.TooManyRequests => exception.Code switch
            {
                "assistant-quota-journalier" => new AssistantUiError(
                    "Vous avez atteint votre quota de 100 questions sur 24 heures. Réessayez plus tard.",
                    exception.Code,
                    statut),
                _ => new AssistantUiError(
                    "Trop de requêtes ont été envoyées. Patientez un instant avant de réessayer.",
                    exception.Code,
                    statut,
                    ReprisePossible: true),
            },

            HttpStatusCode.BadGateway or HttpStatusCode.GatewayTimeout => new AssistantUiError(
                "Le service est momentanément injoignable. Réessayez dans un instant.",
                exception.Code,
                statut,
                ReprisePossible: true),

            HttpStatusCode.ServiceUnavailable => new AssistantUiError(
                "L'assistant est momentanément indisponible. Réessayez dans quelques instants.",
                exception.Code,
                statut,
                ReprisePossible: true),

            _ when statut >= 500 => new AssistantUiError(
                "Le service a rencontré un problème. Réessayez dans un instant.",
                exception.Code,
                statut,
                ReprisePossible: true),

            _ => new AssistantUiError(
                exception.Detail ?? exception.Title,
                exception.Code,
                statut),
        };
    }

    private static string? PremierMessageValidation(ApiException exception) =>
        exception.Errors.Values
            .SelectMany(messages => messages)
            .FirstOrDefault(message => !string.IsNullOrWhiteSpace(message));
}
