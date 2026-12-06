namespace MediaLib.Web.Client.Api;

using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Components.Forms;

public sealed class LivresApi(IBffTransport transport) : BffApiClient(transport), ILivresApi
{
    public Task<PagedResult<LivreResume>> RechercherAsync(
        LivreFiltre filtre,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filtre);

        var query = new List<string>
        {
            $"page={filtre.Page}",
            $"taille={filtre.Taille}",
        };

        AddOptional(query, "titre", filtre.Titre);
        AddOptional(query, "auteur", filtre.Auteur);
        AddOptional(query, "categorieId", filtre.CategorieId?.ToString(System.Globalization.CultureInfo.InvariantCulture));
        AddOptional(query, "tri", filtre.Tri);
        AddOptional(query, "sens", filtre.Sens);

        return GetAsync<PagedResult<LivreResume>>(
            $"/api/livres?{string.Join('&', query)}",
            cancellationToken);
    }

    public async Task<LivreDetail?> ObtenirAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await GetAsync<LivreDetail>($"/api/livres/{id}", cancellationToken);
        }
        catch (ApiException exception) when (exception.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public async Task CreerAsync(
        LivreCreer livre,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(livre);
        await SendJsonAsync(HttpMethod.Post, "/api/livres", livre, cancellationToken);
    }

    public async Task ModifierAsync(
        int id,
        LivreModifier livre,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(livre);
        await SendJsonAsync(HttpMethod.Put, $"/api/livres/{id}", livre, cancellationToken);
    }

    public async Task SupprimerAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        await SendAsync(HttpMethod.Delete, $"/api/livres/{id}", cancellationToken);
    }

    public async Task TeleverserCouvertureAsync(
        int id,
        IBrowserFile fichier,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(fichier);

        using var contenu = fichier.OpenReadStream(maxAllowedSize: 2 * 1024 * 1024, cancellationToken);
        using var requete = new HttpRequestMessage(HttpMethod.Post, $"/api/livres/{id}/couverture")
        {
            Content = new StreamContent(contenu),
        };

        requete.Content.Headers.ContentType = new MediaTypeHeaderValue(
            string.IsNullOrWhiteSpace(fichier.ContentType) ? "application/octet-stream" : fichier.ContentType);
        requete.Content.Headers.ContentDisposition = new ContentDispositionHeaderValue("form-data")
        {
            FileName = $"couverture-{id}",
            Name = "fichier",
        };

        using var response = await Transport.SendAsync(requete, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    public async Task SupprimerCouvertureAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        await SendAsync(HttpMethod.Delete, $"/api/livres/{id}/couverture", cancellationToken);
    }

    public async Task<ImportResultatDto> ImporterCatalogueAsync(
        IBrowserFile fichier,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(fichier);

        using var contenu = fichier.OpenReadStream(maxAllowedSize: 2 * 1024 * 1024, cancellationToken);
        using var requete = new HttpRequestMessage(HttpMethod.Post, "/api/livres/import")
        {
            Content = new StreamContent(contenu),
        };

        requete.Content.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
        requete.Content.Headers.ContentDisposition = new ContentDispositionHeaderValue("form-data")
        {
            FileName = "catalogue.csv",
            Name = "fichier",
        };

        using var response = await Transport.SendAsync(requete, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);

        return await response.Content.ReadFromJsonAsync<ImportResultatDto>(JsonOptions, cancellationToken)
            ?? throw new JsonException("La réponse JSON de l'import est vide.");
    }

    private static void AddOptional(List<string> query, string name, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            query.Add($"{name}={Uri.EscapeDataString(value)}");
        }
    }
}
