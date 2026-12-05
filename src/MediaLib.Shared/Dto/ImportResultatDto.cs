namespace MediaLib.Shared.Dto;

/// <summary>Erreur rencontrée pendant l'import d'une ligne CSV.</summary>
public sealed record ImportErreurDto(int Ligne, string Message);

/// <summary>Résultat d'un import CSV du catalogue.</summary>
public sealed record ImportResultatDto(
    int Crees,
    int MisAJour,
    int Ignores,
    IReadOnlyList<ImportErreurDto> Erreurs);
