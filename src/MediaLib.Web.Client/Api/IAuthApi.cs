namespace MediaLib.Web.Client.Api;

public interface IAuthApi
{
    Task<ProfilDto?> ObtenirProfilAsync(CancellationToken cancellationToken = default);
}
