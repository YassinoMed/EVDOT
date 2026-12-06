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
    .AddInteractiveWebAssemblyComponents();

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
});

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
builder.Services.AddScoped<IReservationsApi, ReservationsApi>();
builder.Services.AddScoped<INotificationsApi, NotificationsApi>();
builder.Services.AddScoped<IAmendesApi, AmendesApi>();
builder.Services.AddScoped<IFavorisApi, FavorisApi>();
builder.Services.AddScoped<IAvisApi, AvisApi>();
builder.Services.AddScoped<IExemplairesApi, ExemplairesApi>();
builder.Services.AddScoped<IStatistiquesApi, StatistiquesApi>();
builder.Services.AddScoped<ICompteApi, CompteApi>();
builder.Services.AddScoped<IJournalAuditApi, JournalAuditApi>();
builder.Services.AddScoped<IMaintenanceApi, MaintenanceApi>();
builder.Services.AddScoped<IBffBrowserClient, BffBrowserClient>();

var app = builder.Build();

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
app.Map("/api/{**path}", (HttpContext context, BffProxy proxy) => proxy.ForwardAsync(context));

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(MediaLib.Web.Client.App).Assembly);

app.Run();
