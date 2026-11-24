using MediaLib.Shared;
using MediaLib.Shared.Dto;

namespace MediaLib.Web.Client.Api;

/// <summary>
/// Implémentation provisoire (mock) pour permettre la compilation et le rendu du frontend.
/// À remplacer par le client HTTP vers le BFF une fois l'histoire E5-1 implémentée.
/// </summary>
public class LivresApiMock : ILivresApi
{
    public Task<PagedResult<LivreResume>> RechercherAsync(LivreFiltre filtre)
    {
        var livres = new List<LivreResume>
        {
            new(1, "Le Petit Prince", "Antoine de Saint-Exupéry", 1),
            new(2, "1984", "George Orwell", 2),
            new(3, "L'Étranger", "Albert Camus", 1),
        };

        var result = new PagedResult<LivreResume>(
            livres,
            filtre.Page,
            filtre.Taille,
            livres.Count
        );

        return Task.FromResult(result);
    }

    public Task<List<CategorieDto>> ListerCategoriesAsync()
    {
        return Task.FromResult(new List<CategorieDto>
        {
            new(1, "Roman"),
            new(2, "Science-fiction"),
        });
    }
}
