namespace MediaLib.Web.Client.Api;

using MediaLib.Shared.Dto;

public interface IWorkflowApi
{
    Task<IReadOnlyList<WorkflowDefinitionDto>> ListerAsync(CancellationToken cancellationToken = default);

    Task<WorkflowDefinitionDto> CreerAsync(
        WorkflowCreationRequest demande,
        CancellationToken cancellationToken = default);

    Task<WorkflowDefinitionDto> ActiverAsync(Guid id, CancellationToken cancellationToken = default);

    Task<WorkflowDefinitionDto> DesactiverAsync(Guid id, CancellationToken cancellationToken = default);

    Task ExecuterAsync(
        Guid id,
        WorkflowExecutionRequest demande,
        CancellationToken cancellationToken = default);
}

public sealed class WorkflowApi(IBffTransport transport) : BffApiClient(transport), IWorkflowApi
{
    private const string Base = "/api/admin/workflows";

    public async Task<IReadOnlyList<WorkflowDefinitionDto>> ListerAsync(
        CancellationToken cancellationToken = default)
    {
        var liste = await GetAsync<List<WorkflowDefinitionDto>>(Base, cancellationToken);
        return liste;
    }

    public Task<WorkflowDefinitionDto> CreerAsync(
        WorkflowCreationRequest demande,
        CancellationToken cancellationToken = default) =>
        SendJsonAsync<WorkflowDefinitionDto, WorkflowCreationRequest>(
            HttpMethod.Post,
            Base,
            demande,
            cancellationToken);

    public Task<WorkflowDefinitionDto> ActiverAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        SendJsonAsync<WorkflowDefinitionDto, object>(
            HttpMethod.Post,
            $"{Base}/{id}/activer",
            new { },
            cancellationToken);

    public Task<WorkflowDefinitionDto> DesactiverAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        SendJsonAsync<WorkflowDefinitionDto, object>(
            HttpMethod.Post,
            $"{Base}/{id}/desactiver",
            new { },
            cancellationToken);

    public Task ExecuterAsync(
        Guid id,
        WorkflowExecutionRequest demande,
        CancellationToken cancellationToken = default) =>
        SendJsonAsync<WorkflowExecutionRequest>(
            HttpMethod.Post,
            $"{Base}/{id}/executer",
            demande,
            cancellationToken);
}
