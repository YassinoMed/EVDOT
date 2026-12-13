namespace MediaLib.Application.Recommendations;

using MediaLib.Domain;
using MediaLib.Shared.Dto;

/// <summary>Moteur de recommandation hybride explicable (ADR 0018, MediaLib 3.0).</summary>
public interface IRecommandationAvanceeService
{
    /// <summary>Recommandations personnalisées pour un membre (exclut déjà empruntés, favoris, indisponibles).</summary>
    Task<Resultat<RecommandationsResultat>> PourMoiAsync(
        string utilisateurId,
        int? limite,
        CancellationToken ct = default);

    /// <summary>Livres similaires à un livre de référence (contenu + sémantique), public.</summary>
    Task<Resultat<RecommandationsResultat>> SimilairesAsync(
        int livreId,
        int? limite,
        CancellationToken ct = default);

    /// <summary>Livres les plus empruntés du fonds (disponibles), public — sert aussi le cold-start.</summary>
    Task<Resultat<RecommandationsResultat>> TendanceAsync(
        int? limite,
        CancellationToken ct = default);

    /// <summary>Enregistre un retour utilisateur sur une recommandation (tracé au journal d'audit).</summary>
    Task<Resultat<bool>> EnregistrerFeedbackAsync(
        string utilisateurId,
        int livreId,
        string type,
        CancellationToken ct = default);
}
