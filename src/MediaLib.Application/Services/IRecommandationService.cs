namespace MediaLib.Application.Services;

using MediaLib.Shared.Dto;

public interface IRecommandationService
{
    Task<List<LivreResume>> PourMembreAsync(
        string utilisateurId,
        int limite,
        CancellationToken ct = default);
}
