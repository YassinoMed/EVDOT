namespace MediaLib.Shared.Dto;

/// <summary>Emprunt exposé au personnel avec l'identité du membre.</summary>
public sealed record EmpruntAdminDto(
    int Id,
    int LivreId,
    string LivreTitre,
    string LivreAuteur,
    string UtilisateurId,
    string UtilisateurEmail,
    string UtilisateurNomComplet,
    DateTimeOffset DateEmprunt,
    DateTimeOffset DateRetourPrevue,
    DateTimeOffset? DateRetourEffective,
    bool EnRetard,
    int NombreProlongations = 0);
