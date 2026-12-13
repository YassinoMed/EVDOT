namespace MediaLib.Web.Client.Components.Assistant;

/// <summary>
/// Entrée du fil de conversation côté interface. La clé locale garantit un rendu
/// stable même lorsqu'un message utilisateur n'a pas encore d'identifiant serveur.
/// </summary>
public sealed record AssistantChatEntry(
    Guid Cle,
    Guid? MessageId,
    string Role,
    string Contenu,
    DateTimeOffset CreeLe,
    IReadOnlyList<AssistantCitationDto> Citations,
    IReadOnlyList<AssistantSourceDto> Sources,
    string? Fournisseur = null,
    string? Modele = null,
    int? JetonsEntree = null,
    int? JetonsSortie = null,
    int? LatenceMs = null,
    bool EnErreur = false)
{
    public bool EstAssistant => string.Equals(Role, "assistant", StringComparison.Ordinal);

    public bool EstUtilisateur => !EstAssistant;
}
