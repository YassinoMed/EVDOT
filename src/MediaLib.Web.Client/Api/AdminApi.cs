namespace MediaLib.Web.Client.Api;

public sealed class AdminApi(IBffTransport transport) : BffApiClient(transport), IAdminApi
{
    public Task<List<UtilisateurAdminDto>> ListerUtilisateursAsync(
        CancellationToken cancellationToken = default) =>
        GetAsync<List<UtilisateurAdminDto>>("/api/admin/utilisateurs", cancellationToken);

    public async Task ChangerRoleAsync(
        string utilisateurId,
        string role,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(utilisateurId);
        ArgumentException.ThrowIfNullOrWhiteSpace(role);

        var demande = new ChangerRoleRequest { Role = role };
        await SendJsonAsync(HttpMethod.Put, $"/api/admin/utilisateurs/{Uri.EscapeDataString(utilisateurId)}/role", demande, cancellationToken);
    }

    public async Task DesactiverAsync(
        string utilisateurId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(utilisateurId);
        await SendAsync(
            HttpMethod.Put,
            $"/api/admin/utilisateurs/{Uri.EscapeDataString(utilisateurId)}/desactiver",
            cancellationToken);
    }

    public async Task ReactiverAsync(
        string utilisateurId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(utilisateurId);
        await SendAsync(
            HttpMethod.Put,
            $"/api/admin/utilisateurs/{Uri.EscapeDataString(utilisateurId)}/reactiver",
            cancellationToken);
    }

    public async Task SupprimerUtilisateurAsync(
        string utilisateurId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(utilisateurId);
        await SendAsync(
            HttpMethod.Delete,
            $"/api/admin/utilisateurs/{Uri.EscapeDataString(utilisateurId)}",
            cancellationToken);
    }
}
