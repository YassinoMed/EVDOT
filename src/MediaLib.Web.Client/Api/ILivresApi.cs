using MediaLib.Shared;
using MediaLib.Shared.Dto;

namespace MediaLib.Web.Client.Api;

public interface ILivresApi
{
    Task<PagedResult<LivreResume>> RechercherAsync(LivreFiltre filtre);
    Task<List<CategorieDto>> ListerCategoriesAsync();
}
