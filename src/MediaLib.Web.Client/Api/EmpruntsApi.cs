namespace MediaLib.Web.Client.Api;

public sealed class EmpruntsApi(IBffTransport transport) : BffApiClient(transport), IEmpruntsApi
{
    public Task<List<EmpruntDto>> MesEmpruntsAsync(CancellationToken cancellationToken = default) =>
        GetAsync<List<EmpruntDto>>("/api/emprunts/moi", cancellationToken);

    public Task<PagedResult<EmpruntAdminDto>> ListerAsync(
        bool uniquementEnRetard = false,
        int page = 1,
        int taille = 20,
        CancellationToken cancellationToken = default)
    {
        var baseUri = uniquementEnRetard ? "/api/emprunts?enRetard=true" : "/api/emprunts";
        return GetAsync<PagedResult<EmpruntAdminDto>>(
            $"{baseUri}&page={page}&taille={taille}",
            cancellationToken);
    }

    public async Task EmprunterAsync(
        int livreId,
        CancellationToken cancellationToken = default)
    {
        var demande = new EmpruntCreer { LivreId = livreId };
        await SendJsonAsync(HttpMethod.Post, "/api/emprunts", demande, cancellationToken);
    }

    public async Task RetournerAsync(
        int empruntId,
        CancellationToken cancellationToken = default)
    {
        await SendAsync(HttpMethod.Post, $"/api/emprunts/{empruntId}/retour", cancellationToken);
    }

    public async Task<EmpruntDto> ProlongerAsync(
        int empruntId,
        CancellationToken cancellationToken = default)
    {
        return await SendJsonAsync<EmpruntDto, object>(
            HttpMethod.Post,
            $"/api/emprunts/{empruntId}/prolonger",
            new { },
            cancellationToken);
    }
}
