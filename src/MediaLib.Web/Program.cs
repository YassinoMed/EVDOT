using MediaLib.Shared.Constants;
using MediaLib.Web.Auth;
using MediaLib.Web.Bff;
using MediaLib.Web.Client.Api;
using MediaLib.Web.Components;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddInteractiveWebAssemblyComponents()
    .AddAuthenticationStateSerialization();

builder.Services.AddDistributedMemoryCache();
builder.Services.Configure<BffOptions>(builder.Configuration.GetSection(BffOptions.SectionName));
builder.Services.AddHttpClient("MediaLibApi", (serviceProvider, client) =>
{
    var options = serviceProvider
        .GetRequiredService<Microsoft.Extensions.Options.IOptions<BffOptions>>()
        .Value;

    var baseUrl = options.ApiBaseUrl.TrimEnd('/') + "/";
    client.BaseAddress = new Uri(baseUrl, UriKind.Absolute);
    client.Timeout = TimeSpan.FromSeconds(30);
})
.AddStandardResilienceHandler(); // E6 : retries + circuit breaker sur le BFF → API

builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "RequestVerificationToken";
    options.Cookie.Name = "__Host-medialib-csrf";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.Path = "/";
});

builder.Services.AddAuthentication(BffSessionAuthenticationHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, BffSessionAuthenticationHandler>(
        BffSessionAuthenticationHandler.SchemeName,
        _ => { });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(
        Politiques.PeutEmprunter,
        policy => policy.RequireRole(Roles.Membre, Roles.Bibliothecaire, Roles.Admin));
    options.AddPolicy(
        Politiques.PeutGererCatalogue,
        policy => policy.RequireRole(Roles.Bibliothecaire, Roles.Admin));
    options.AddPolicy(
        Politiques.EstAdmin,
        policy => policy.RequireRole(Roles.Admin));
});

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<AuthenticationStateProvider, MediaLib.Web.Auth.RevalidatingServerAuthenticationStateProvider>();

builder.Services.AddSingleton<BffCookie>();
builder.Services.AddSingleton<BffSessionService>();
builder.Services.AddSingleton<BffApiService>();
builder.Services.AddScoped<BffProxy>();

builder.Services.AddScoped<IBffTransport, ServerBffTransport>();
builder.Services.AddScoped<ILivresApi, LivresApi>();
builder.Services.AddScoped<IAuteursApi, AuteursApi>();
builder.Services.AddScoped<ICategoriesApi, CategoriesApi>();
builder.Services.AddScoped<IEmpruntsApi, EmpruntsApi>();
builder.Services.AddScoped<IAdminApi, AdminApi>();
builder.Services.AddScoped<IAuthApi, AuthApi>();
builder.Services.AddScoped<IWorkflowApi, WorkflowApi>();
builder.Services.AddScoped<IReservationsApi, ReservationsApi>();
builder.Services.AddScoped<INotificationsApi, NotificationsApi>();
builder.Services.AddScoped<IAmendesApi, AmendesApi>();
builder.Services.AddScoped<IFavorisApi, FavorisApi>();
builder.Services.AddScoped<IAvisApi, AvisApi>();
builder.Services.AddScoped<IExemplairesApi, ExemplairesApi>();
builder.Services.AddScoped<IStatistiquesApi, StatistiquesApi>();
builder.Services.AddScoped<ICompteApi, CompteApi>();
builder.Services.AddScoped<IJournalAuditApi, JournalAuditApi>();
builder.Services.AddScoped<IAssistantApi, AssistantApi>();
builder.Services.AddScoped<IMaintenanceApi, MaintenanceApi>();
builder.Services.AddScoped<IBffBrowserClient, BffBrowserClient>();

var app = builder.Build();

// E6-3 : en-têtes de sécurité côté hôte Web. La CSP reste en report-only (SECURITY.md S-02)
// tant qu'elle n'a pas été observée sans violation : policy compatible Blazor Auto
// (WebCIL + SignalR), aucun changement de comportement bloquant.
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    context.Response.Headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
    context.Response.Headers["Content-Security-Policy-Report-Only"] =
        "default-src 'self'; script-src 'self' 'wasm-unsafe-eval' 'unsafe-inline'; " +
        "style-src 'self' 'unsafe-inline'; img-src 'self' data: blob:; font-src 'self' data:; " +
        "connect-src 'self' ws: wss:; object-src 'none'; base-uri 'self'; frame-ancestors 'none'";

    await next().ConfigureAwait(false);
});

if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapBffEndpoints();
app.MapAuthExternesBff();
app.Map("/api/{**path}", (HttpContext context, BffProxy proxy) => proxy.ForwardAsync(context));

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(MediaLib.Web.Client.App).Assembly);

app.Run();
