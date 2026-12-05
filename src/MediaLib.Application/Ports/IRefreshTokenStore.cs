namespace MediaLib.Application.Ports;

using MediaLib.Domain.Entities;

/// <summary>Magasin des jetons de refresh : stockage haché, rotation atomique et révocation.</summary>
public interface IRefreshTokenStore
{
    Task EnregistrerAsync(RefreshToken jeton, CancellationToken ct = default);
    Task<RefreshToken?> TrouverParEmpreinteAsync(string empreinte, CancellationToken ct = default);
    Task ConsommerAsync(RefreshToken jetonConsomme, RefreshToken nouveauJeton, CancellationToken ct = default);
    Task RevoquerFamilleAsync(Guid famille, CancellationToken ct = default);
    Task RevoquerTousUtilisateurAsync(string utilisateurId, CancellationToken ct = default);
}
