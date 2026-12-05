namespace MediaLib.Domain.Entities;

/// <summary>Livre mis en favori par un membre.</summary>
public sealed class Favori
{
    private Favori()
    {
    }

    public Favori(int id, string utilisateurId, int livreId, DateTimeOffset dateAjout)
    {
        if (string.IsNullOrWhiteSpace(utilisateurId))
        {
            throw new ArgumentException("L'identifiant utilisateur est requis.", nameof(utilisateurId));
        }

        if (livreId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(livreId), "Le livre est requis.");
        }

        Id = id;
        UtilisateurId = utilisateurId;
        LivreId = livreId;
        DateAjout = dateAjout;
    }

    public int Id { get; private set; }
    public string UtilisateurId { get; private set; } = string.Empty;
    public int LivreId { get; private set; }
    public DateTimeOffset DateAjout { get; private set; }
}
