namespace MediaLib.Application.Services;

using MediaLib.Domain;
using MediaLib.Shared.Dto;

public interface IFavoriService
{
    Task<List<FavoriDto>> MesFavorisAsync(string utilisateurId, CancellationToken ct = default);

    Task<Resultat<bool>> AjouterAsync(string utilisateurId, int livreId, CancellationToken ct = default);

    Task<Resultat<bool>> SupprimerAsync(string utilisateurId, int livreId, CancellationToken ct = default);
}
