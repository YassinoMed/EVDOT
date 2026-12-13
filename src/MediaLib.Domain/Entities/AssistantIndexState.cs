namespace MediaLib.Domain.Entities;

/// <summary>
/// État global de l'index de l'assistant (ligne unique Id = 1).
/// Aucun contenu : uniquement des indicateurs d'exécution de la réindexation.
/// </summary>
public sealed class AssistantIndexState
{
    private AssistantIndexState()
    {
    }

    public AssistantIndexState(DateTimeOffset? derniereIndexation, int nombreChunks, string statut, string? derniereErreur)
    {
        if (string.IsNullOrWhiteSpace(statut))
        {
            throw new ArgumentException("Le statut est requis.", nameof(statut));
        }

        Id = 1;
        DerniereIndexation = derniereIndexation;
        NombreChunks = nombreChunks;
        Statut = statut;
        DerniereErreur = string.IsNullOrWhiteSpace(derniereErreur) ? null : derniereErreur[..Math.Min(derniereErreur.Length, 500)];
    }

    public int Id { get; private set; }

    public DateTimeOffset? DerniereIndexation { get; private set; }

    public int NombreChunks { get; private set; }

    public string Statut { get; private set; } = string.Empty;

    public string? DerniereErreur { get; private set; }

    public void MettreAJour(DateTimeOffset date, int nombreChunks, string statut, string? erreur)
    {
        if (string.IsNullOrWhiteSpace(statut))
        {
            throw new ArgumentException("Le statut est requis.", nameof(statut));
        }

        DerniereIndexation = date;
        NombreChunks = nombreChunks;
        Statut = statut;
        DerniereErreur = string.IsNullOrWhiteSpace(erreur) ? null : erreur[..Math.Min(erreur.Length, 500)];
    }
}
