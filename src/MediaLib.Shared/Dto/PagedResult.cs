namespace MediaLib.Shared.Dto;

public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int Taille, int Total)
{
    public PagedResult() : this(Array.Empty<T>(), 1, 20, 0) { }
}
