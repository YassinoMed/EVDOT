namespace MediaLib.Domain.Entities;

/// <summary>
/// Conversation d'un utilisateur avec l'assistant documentaire.
/// Propriété stricte : seule la conversation d'un utilisateur lui est accessible.
/// </summary>
public sealed class AssistantConversation
{
    public const int TitreLongueurMax = 120;

    private AssistantConversation()
    {
    }

    public AssistantConversation(Guid id, string utilisateurId, string titre, DateTimeOffset creeLe)
    {
        if (string.IsNullOrWhiteSpace(utilisateurId))
        {
            throw new ArgumentException("L'identifiant utilisateur est requis.", nameof(utilisateurId));
        }

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        UtilisateurId = utilisateurId;
        Titre = NormaliserTitre(titre);
        CreeLe = creeLe;
        MisAJourLe = creeLe;
    }

    public Guid Id { get; private set; }

    public string UtilisateurId { get; private set; } = string.Empty;

    public string Titre { get; private set; } = string.Empty;

    public DateTimeOffset CreeLe { get; private set; }

    public DateTimeOffset MisAJourLe { get; private set; }

    public bool EstArchivee { get; private set; }

    /// <summary>Test d'appartenance utilisé par tous les accès aux conversations.</summary>
    public bool AppartientA(string utilisateurId)
        => string.Equals(UtilisateurId, utilisateurId, StringComparison.Ordinal);

    public void Toucher(DateTimeOffset maintenant)
    {
        if (maintenant > MisAJourLe)
        {
            MisAJourLe = maintenant;
        }
    }

    public void Archiver() => EstArchivee = true;

    private static string NormaliserTitre(string titre)
    {
        var nettoye = titre.Trim();
        if (nettoye.Length > TitreLongueurMax)
        {
            nettoye = nettoye[..TitreLongueurMax];
        }

        return nettoye.Length == 0 ? "Nouvelle conversation" : nettoye;
    }
}
