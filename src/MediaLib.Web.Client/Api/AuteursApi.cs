namespace MediaLib.Web.Client.Api;

public sealed class AuteursApi(IBffTransport transport) : BffApiClient(transport), IAuteursApi
{
    public Task<List<AuteurDto>> ListerAsync(CancellationToken cancellationToken = default) =>
        GetAsync<List<AuteurDto>>("/api/auteurs", cancellationToken);

    public async Task CreerAsync(
        AuteurCreer auteur,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(auteur);
        await SendJsonAsync(HttpMethod.Post, "/api/auteurs", auteur, cancellationToken);
    }

    public async Task ModifierAsync(
        int id,
        AuteurCreer auteur,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(auteur);
        await SendJsonAsync(HttpMethod.Put, $"/api/auteurs/{id}", auteur, cancellationToken);
    }

    public async Task SupprimerAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        await SendAsync(HttpMethod.Delete, $"/api/auteurs/{id}", cancellationToken);
    }
}
