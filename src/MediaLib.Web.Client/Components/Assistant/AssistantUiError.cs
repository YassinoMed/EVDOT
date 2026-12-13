namespace MediaLib.Web.Client.Components.Assistant;

/// <summary>
/// Erreur présentable à l'utilisateur : message sûr, code métier éventuel et
/// action de reprise explicite. Aucun détail interne n'y transite.
/// </summary>
public sealed record AssistantUiError(
    string Message,
    string? Code = null,
    int? Statut = null,
    string? ActionLibelle = null,
    string? ActionUrl = null,
    bool ReprisePossible = false,
    string? Aide = null);
