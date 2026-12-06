namespace MediaLib.Web.Client.Api;

public sealed class CategoriesApi(IBffTransport transport) : BffApiClient(transport), ICategoriesApi
{
    public Task<List<CategorieDto>> ListerAsync(CancellationToken cancellationToken = default) =>
        GetAsync<List<CategorieDto>>("/api/categories", cancellationToken);

    public async Task CreerAsync(
        CategorieCreer categorie,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(categorie);
        await SendJsonAsync(HttpMethod.Post, "/api/categories", categorie, cancellationToken);
    }

    public async Task ModifierAsync(
        int id,
        CategorieCreer categorie,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(categorie);
        await SendJsonAsync(HttpMethod.Put, $"/api/categories/{id}", categorie, cancellationToken);
    }

    public async Task SupprimerAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        await SendAsync(HttpMethod.Delete, $"/api/categories/{id}", cancellationToken);
    }
}
