namespace MediaLib.Domain.Entities;

/// <summary>Rôle d'un message de conversation assistant.</summary>
public enum RoleAssistantMessage
{
    Utilisateur = 0,
    Assistant = 1,
}

/// <summary>
/// Message d'une conversation assistant. Le contenu utilisateur est borné
/// (même borne que la question acceptée par l'API) et le contenu assistant est tronqué.
/// </summary>
public sealed class AssistantMessage
{
    public const int ContenuUtilisateurLongueurMax = 2000;
    public const int ContenuAssistantLongueurMax = 8000;

    private AssistantMessage()
    {
    }

    public AssistantMessage(
        Guid id,
        Guid conversationId,
        RoleAssistantMessage role,
        string contenu,
        DateTimeOffset creeLe,
        string? fournisseur = null,
        string? modele = null,
        int? jetonsEntree = null,
        int? jetonsSortie = null,
        int? latenceMs = null)
    {
        if (conversationId == Guid.Empty)
        {
            throw new ArgumentException("La conversation est requise.", nameof(conversationId));
        }

        if (string.IsNullOrWhiteSpace(contenu))
        {
            throw new ArgumentException("Le contenu est requis.", nameof(contenu));
        }

        var longueurMax = role == RoleAssistantMessage.Utilisateur
            ? ContenuUtilisateurLongueurMax
            : ContenuAssistantLongueurMax;

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        ConversationId = conversationId;
        Role = role;
        Contenu = Tronquer(contenu.Trim(), longueurMax);
        CreeLe = creeLe;
        Fournisseur = fournisseur;
        Modele = modele;
        JetonsEntree = jetonsEntree;
        JetonsSortie = jetonsSortie;
        LatenceMs = latenceMs;
    }

    public Guid Id { get; private set; }

    public Guid ConversationId { get; private set; }

    public RoleAssistantMessage Role { get; private set; }

    public string Contenu { get; private set; } = string.Empty;

    public DateTimeOffset CreeLe { get; private set; }

    /// <summary>Fournisseur ayant produit la réponse (jamais de clé ni d'URL signée).</summary>
    public string? Fournisseur { get; private set; }

    public string? Modele { get; private set; }

    public int? JetonsEntree { get; private set; }

    public int? JetonsSortie { get; private set; }

    public int? LatenceMs { get; private set; }

    private static string Tronquer(string valeur, int longueurMax)
        => valeur.Length <= longueurMax ? valeur : valeur[..longueurMax];
}
