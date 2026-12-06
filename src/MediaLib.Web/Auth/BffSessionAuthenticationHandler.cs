using System.Security.Claims;
using System.Text.Encodings.Web;
using MediaLib.Web.Bff;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace MediaLib.Web.Auth;

public sealed class BffSessionAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    BffSessionService sessions,
    BffCookie cookie)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "BffSession";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var sessionId = cookie.ReadSessionId(Context);
        var session = await sessions.GetAsync(sessionId, Context.RequestAborted);

        if (session is null || !session.Profile.Actif)
        {
            return AuthenticateResult.NoResult();
        }

        var identity = new BffClaimsIdentity(
            sessionId!,
            session.Profile,
            Scheme.Name);

        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name);
        return AuthenticateResult.Success(ticket);
    }

    protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.ContentType = "application/problem+json";
        await Response.WriteAsJsonAsync(
            new
            {
                type = "https://medialib.local/problemes/401",
                title = "Non authentifié",
                status = StatusCodes.Status401Unauthorized,
                traceId = Context.TraceIdentifier,
            },
            Context.RequestAborted);
    }

    protected override async Task HandleForbiddenAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        Response.ContentType = "application/problem+json";
        await Response.WriteAsJsonAsync(
            new
            {
                type = "https://medialib.local/problemes/403",
                title = "Accès refusé",
                status = StatusCodes.Status403Forbidden,
                traceId = Context.TraceIdentifier,
            },
            Context.RequestAborted);
    }
}
