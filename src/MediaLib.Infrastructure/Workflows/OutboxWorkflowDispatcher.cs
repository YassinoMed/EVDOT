namespace MediaLib.Infrastructure.Workflows;

using MediaLib.Application.Workflows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

/// <summary>
/// Dispatcher d'outbox (BackgroundService) : consomme les messages en attente
/// (déclencheurs de workflow), reprend les runs échus et fait expirer les
/// approbations. Idempotent par (Type, AggregateId) ; échec → retry borné → Dead.
/// Polling `Workflows:DelaiPollSecondes` (défaut 15 s), lot `Workflows:LotMaximum`.
/// </summary>
public sealed partial class OutboxWorkflowDispatcher(
    IServiceScopeFactory scopeFactory,
    IOptions<WorkflowOptions> optionsAccessor,
    ILogger<OutboxWorkflowDispatcher> logger) : BackgroundService
{
    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Dispatcher d'outbox désactivé (Workflows:DispatcherActif=false).")]
    private partial void LogDesactive();

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Cycle du dispatcher d'outbox en échec ; nouvelle tentative dans {Delai}s.")]
    private partial void LogCycleEnEchec(Exception exception, int delai);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Message d'outbox {Type}/{Aggregate} en échec (tentative {Tentatives}).")]
    private partial void LogMessageEnEchec(Exception exception, string type, string aggregate, int tentatives);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!optionsAccessor.Value.DispatcherActif)
        {
            LogDesactive();
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await TraiterCycleAsync(stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                LogCycleEnEchec(exception, optionsAccessor.Value.DelaiPollSecondes);
            }

            try
            {
                await Task.Delay(
                    TimeSpan.FromSeconds(optionsAccessor.Value.DelaiPollSecondes),
                    stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    private async Task TraiterCycleAsync(CancellationToken stoppingToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var outbox = scope.ServiceProvider.GetRequiredService<IOutboxStore>();
        var runner = scope.ServiceProvider.GetRequiredService<IWorkflowRunner>();
        var options = scope.ServiceProvider.GetRequiredService<IOptions<WorkflowOptions>>().Value;

        var messages = await outbox
            .EnAttenteAsync(options.LotMaximum, stoppingToken)
            .ConfigureAwait(false);
        foreach (var message in messages)
        {
            stoppingToken.ThrowIfCancellationRequested();
            try
            {
                var resultat = await runner.TraiterMessageAsync(message, stoppingToken).ConfigureAwait(false);
                message.MarquerTraitee(DateTimeOffset.UtcNow);
                if (!resultat.EstSucces)
                {
                    message.MarquerEchec(resultat.Erreur!.Detail, DateTimeOffset.UtcNow);
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                message.MarquerEchec(exception.Message, DateTimeOffset.UtcNow);
                LogMessageEnEchec(exception, message.Type, message.AggregateId, message.Tentatives);
            }

            await outbox.EnregistrerAsync(message, stoppingToken).ConfigureAwait(false);
        }

        await runner.ReprendreRunsEchusAsync(stoppingToken).ConfigureAwait(false);
    }
}
