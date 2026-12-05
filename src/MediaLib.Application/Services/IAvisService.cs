namespace MediaLib.Application.Services;

using MediaLib.Domain;
using MediaLib.Shared.Dto;

public interface IAvisService
{
    Task<Resultat<AvisDto>> PublierAsync(
        int livreId,
        string utilisateurId,
        AvisCreer dto,
        CancellationToken ct = default);

    Task<List<AvisDto>> ParLivreAsync(int livreId, CancellationToken ct = default);

    Task<(List<AvisDto> Items, int Total)> RechercherAsync(
        string? statut,
        int page,
        int taille,
        CancellationToken ct = default);

    Task<Resultat<bool>> ApprouverAsync(int id, string moderateurId, CancellationToken ct = default);

    Task<Resultat<bool>> RefuserAsync(int id, string moderateurId, CancellationToken ct = default);
}
