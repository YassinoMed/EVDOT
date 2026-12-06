namespace MediaLib.Web.Client.Api;

public interface IAuteursApi
{
    Task<List<AuteurDto>> ListerAsync(CancellationToken cancellationToken = default);

    Task CreerAsync(AuteurCreer auteur, CancellationToken cancellationToken = default);

    Task ModifierAsync(int id, AuteurCreer auteur, CancellationToken cancellationToken = default);

    Task SupprimerAsync(int id, CancellationToken cancellationToken = default);
}
