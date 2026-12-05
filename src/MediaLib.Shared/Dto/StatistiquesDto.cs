namespace MediaLib.Shared.Dto;

/// <summary>Activité d'emprunt sur un mois.</summary>
public sealed record PointMensuelDto(string Mois, int Emprunts);

/// <summary>Livre le plus emprunté du tableau de bord.</summary>
public sealed record LivrePopulaireDto(int LivreId, string Titre, int Emprunts);

/// <summary>Statistiques de lecture d'un membre.</summary>
public sealed record StatistiquesMembreDto(
    int EmpruntsTotal,
    int EmpruntsEnCours,
    int EmpruntsEnRetard,
    int EmpruntsRendus,
    int ReservationsActives,
    int Favoris,
    int AvisPublies,
    decimal AmendesImpayees,
    string? CategorieFavorite,
    string? AuteurFavori,
    IReadOnlyList<PointMensuelDto> ActiviteMensuelle);

/// <summary>Indicateurs clés de la médiathèque.</summary>
public sealed record TableauBordDto(
    int Livres,
    int Exemplaires,
    int Disponibles,
    int EmpruntsEnCours,
    int EmpruntsEnRetard,
    int ReservationsEnAttente,
    int AvisEnAttente,
    int Membres,
    decimal AmendesImpayees,
    IReadOnlyList<LivrePopulaireDto> TopLivres,
    IReadOnlyList<PointMensuelDto> EmpruntsParMois);
