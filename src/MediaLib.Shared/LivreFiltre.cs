using System.ComponentModel.DataAnnotations;

namespace MediaLib.Shared;

public record LivreFiltre
{
    [StringLength(100)]
    public string? Titre { get; init; }

    public int? CategorieId { get; init; }

    public int Page { get; init; } = 1;

    [Range(1, 100)]
    public int Taille { get; init; } = 20;
}
