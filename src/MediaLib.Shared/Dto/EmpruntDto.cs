namespace MediaLib.Shared.Dto;

/// <summary>Emprunt exposé au membre propriétaire.</summary>
public sealed record EmpruntDto(
    int Id,
    int LivreId,
    string LivreTitre,
    string LivreAuteur,
    DateTimeOffset DateEmprunt,
    DateTimeOffset DateRetourPrevue,
    DateTimeOffset? DateRetourEffective,
    bool EnRetard,
    int NombreProlongations = 0);
