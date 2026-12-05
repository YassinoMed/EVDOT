namespace MediaLib.Application.Services;

using MediaLib.Shared.Dto;

public interface IStatistiquesService
{
    Task<StatistiquesMembreDto> StatistiquesMembreAsync(string utilisateurId, CancellationToken ct = default);

    Task<TableauBordDto> TableauBordAsync(CancellationToken ct = default);
}
