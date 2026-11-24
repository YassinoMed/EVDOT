namespace MediaLib.Shared.Dto;

public record LivreFiltre(string? Titre = null, string? Auteur = null, int? CategorieId = null, int Page = 1, int Taille = 20);
