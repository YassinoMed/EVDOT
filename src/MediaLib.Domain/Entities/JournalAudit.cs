namespace MediaLib.Domain.Entities;

/// <summary>
/// Trace d'audit append-only des actions sensibles ou mutantes de l'application.
/// Aucun secret ni corps de requête n'y est enregistré.
/// </summary>
public sealed class JournalAudit
{
    private JournalAudit()
    {
    }

    public JournalAudit(
        int id,
        string? utilisateurId,
        string action,
        string entite,
        string? entiteId,
        string? details,
        DateTimeOffset date,
        string? adresseIp)
    {
        if (string.IsNullOrWhiteSpace(action))
        {
            throw new ArgumentException("L'action est requise.", nameof(action));
        }

        if (string.IsNullOrWhiteSpace(entite))
        {
            throw new ArgumentException("L'entité est requise.", nameof(entite));
        }

        Id = id;
        UtilisateurId = utilisateurId;
        Action = action.Trim();
        Entite = entite.Trim();
        EntiteId = entiteId;
        Details = details;
        Date = date;
        AdresseIp = adresseIp;
    }

    public int Id { get; private set; }
    public string? UtilisateurId { get; private set; }
    public string Action { get; private set; } = string.Empty;
    public string Entite { get; private set; } = string.Empty;
    public string? EntiteId { get; private set; }
    public string? Details { get; private set; }
    public DateTimeOffset Date { get; private set; }
    public string? AdresseIp { get; private set; }
}
