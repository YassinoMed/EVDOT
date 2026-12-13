namespace MediaLib.Web.Client.Api;

public interface IAdminApi
{
    Task<List<UtilisateurAdminDto>> ListerUtilisateursAsync(
        CancellationToken cancellationToken = default);

    Task ChangerRoleAsync(
        string utilisateurId,
        string role,
        CancellationToken cancellationToken = default);

    Task DesactiverAsync(
        string utilisateurId,
        CancellationToken cancellationToken = default);

    Task ReactiverAsync(
        string utilisateurId,
        CancellationToken cancellationToken = default);

    Task SupprimerUtilisateurAsync(
        string utilisateurId,
        CancellationToken cancellationToken = default);
}
