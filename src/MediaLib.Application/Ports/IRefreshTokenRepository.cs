namespace MediaLib.Application.Ports;

using MediaLib.Domain.Entities;

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> TrouverParEmpreinteAsync(string empreinte, CancellationToken ct = default);
    Task AjouterAsync(RefreshToken jeton, CancellationToken ct = default);
    void Supprimer(RefreshToken jeton);
    Task<List<RefreshToken>> ParUtilisateurAsync(string utilisateurId, CancellationToken ct = default);
}
