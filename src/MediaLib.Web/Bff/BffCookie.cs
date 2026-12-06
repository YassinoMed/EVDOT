namespace MediaLib.Web.Bff;

public sealed class BffCookie
{
    public const string SessionCookieName = "__Host-medialib-session";

    public string? ReadSessionId(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return context.Request.Cookies[SessionCookieName];
    }

    public void WriteSessionId(HttpContext context, string sessionId, DateTimeOffset expiresAt)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);

        context.Response.Cookies.Append(
            SessionCookieName,
            sessionId,
            CreateOptions(expiresAt));
    }

    public void DeleteSessionId(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        context.Response.Cookies.Delete(
            SessionCookieName,
            CreateOptions(DateTimeOffset.UnixEpoch));
    }

    private static CookieOptions CreateOptions(DateTimeOffset expiresAt) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        IsEssential = true,
        Path = "/",
        Expires = expiresAt,
    };
}
