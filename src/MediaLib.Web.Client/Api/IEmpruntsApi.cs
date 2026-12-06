namespace MediaLib.Web.Client.Api;

public interface IEmpruntsApi
{
    Task<List<EmpruntDto>> MesEmpruntsAsync(CancellationToken cancellationToken = default);

    Task<PagedResult<EmpruntAdminDto>> ListerAsync(
        bool uniquementEnRetard = false,
        int page = 1,
        int taille = 20,
        CancellationToken cancellationToken = default);

    Task EmprunterAsync(
        int livreId,
        CancellationToken cancellationToken = default);

    Task RetournerAsync(
        int empruntId,
        CancellationToken cancellationToken = default);

    Task<EmpruntDto> ProlongerAsync(
        int empruntId,
        CancellationToken cancellationToken = default);
}
