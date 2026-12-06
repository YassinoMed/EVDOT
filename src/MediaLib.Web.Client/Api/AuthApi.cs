namespace MediaLib.Web.Client.Api;

public sealed class AuthApi(IBffTransport transport) : BffApiClient(transport), IAuthApi
{
    public async Task<ProfilDto?> ObtenirProfilAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await GetAsync<ProfilDto>("/bff/user", cancellationToken);
        }
        catch (ApiException exception) when (exception.IsUnauthorized)
        {
            return null;
        }
    }
}
