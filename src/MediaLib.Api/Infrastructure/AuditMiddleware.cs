namespace MediaLib.Api.Infrastructure;

using System.Security.Claims;
using MediaLib.Application.Ports;

/// <summary>
/// Trace d'audit automatique de toute mutation /api : méthode, chemin, statut, auteur et IP.
/// Aucun corps de requête ni secret n'est journalisé.
/// </summary>
public sealed class AuditMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, IAuditWriter audit)
    {
        var estMutation = !HttpMethods.IsGet(context.Request.Method)
            && !HttpMethods.IsHead(context.Request.Method)
            && !HttpMethods.IsOptions(context.Request.Method)
            && context.Request.Path.StartsWithSegments("/api");

        if (!estMutation)
        {
            await next(context).ConfigureAwait(false);
            return;
        }

        var chemin = context.Request.Path.Value ?? string.Empty;
        var methode = context.Request.Method;
        var utilisateurId = context.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? context.User.FindFirstValue("sub");
        var adresseIp = context.Connection.RemoteIpAddress?.ToString();

        await next(context).ConfigureAwait(false);

        try
        {
            await audit
                .EnregistrerAsync(
                    utilisateurId,
                    $"{methode} {chemin}",
                    "RequeteHttp",
                    null,
                    $"statut={(int)context.Response.StatusCode}",
                    adresseIp)
                .ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is InvalidOperationException or IOException)
        {
            // L'audit ne doit jamais faire échouer la requête traitée.
        }
    }
}

public static class AuditMiddlewareExtensions
{
    public static IApplicationBuilder UseAuditing(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        return app.UseMiddleware<AuditMiddleware>();
    }
}
