namespace MediaLib.Web.Client.Api;

public interface ICategoriesApi
{
    Task<List<CategorieDto>> ListerAsync(CancellationToken cancellationToken = default);

    Task CreerAsync(CategorieCreer categorie, CancellationToken cancellationToken = default);

    Task ModifierAsync(int id, CategorieCreer categorie, CancellationToken cancellationToken = default);

    Task SupprimerAsync(int id, CancellationToken cancellationToken = default);
}
