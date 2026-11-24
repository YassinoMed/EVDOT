namespace MediaLib.Shared;

public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int Taille, int Total);
