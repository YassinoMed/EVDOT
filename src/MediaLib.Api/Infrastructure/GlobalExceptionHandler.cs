namespace MediaLib.Api.Infrastructure;

using MediaLib.Application.Exceptions;
using MediaLib.Domain;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;

public sealed partial class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) => _logger = logger;

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        ArgumentNullException.ThrowIfNull(exception);

        if (exception is ConcurrencyException)
        {
            LogConflitConcurrence(_logger, exception);
            var conflict = ErreurMetier.ConflitConcurrence.Problem(httpContext);
            await conflict.ExecuteAsync(httpContext).ConfigureAwait(false);
            return true;
        }

        if (exception is AssistantUnavailableException or AssistantProviderException)
        {
            LogFournisseurIndisponible(_logger, exception);
            var indisponible = ErreurMetier.AssistantIndisponible.Problem(httpContext);
            await indisponible.ExecuteAsync(httpContext).ConfigureAwait(false);
            return true;
        }

        LogErreurInterne(_logger, exception);
        var erreur = new ErreurMetier(
            "erreur-interne",
            "Erreur interne",
            "Une erreur inattendue est survenue.",
            StatusCodes.Status500InternalServerError);
        var resultat = erreur.Problem(httpContext);
        await resultat.ExecuteAsync(httpContext).ConfigureAwait(false);
        return true;
    }

    [LoggerMessage(
        EventId = 5000,
        Level = LogLevel.Error,
        Message = "Erreur non gérée pendant le traitement de la requête.")]
    private static partial void LogErreurInterne(ILogger logger, Exception exception);

    [LoggerMessage(
        EventId = 5001,
        Level = LogLevel.Warning,
        Message = "Conflit de concurrence détecté.")]
    private static partial void LogConflitConcurrence(ILogger logger, Exception exception);

    [LoggerMessage(
        EventId = 5002,
        Level = LogLevel.Warning,
        Message = "Fournisseur d'assistant indisponible (sans détail sensible).")]
    private static partial void LogFournisseurIndisponible(ILogger logger, Exception exception);
}
