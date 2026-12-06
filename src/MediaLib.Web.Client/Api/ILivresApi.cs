namespace MediaLib.Web.Client.Api;

using Microsoft.AspNetCore.Components.Forms;

public interface ILivresApi
{
    Task<PagedResult<LivreResume>> RechercherAsync(
        LivreFiltre filtre,
        CancellationToken cancellationToken = default);

    Task<LivreDetail?> ObtenirAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task CreerAsync(
        LivreCreer livre,
        CancellationToken cancellationToken = default);

    Task ModifierAsync(
        int id,
        LivreModifier livre,
        CancellationToken cancellationToken = default);

    Task SupprimerAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task TeleverserCouvertureAsync(
        int id,
        IBrowserFile fichier,
        CancellationToken cancellationToken = default);

    Task SupprimerCouvertureAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<ImportResultatDto> ImporterCatalogueAsync(
        IBrowserFile fichier,
        CancellationToken cancellationToken = default);
}
