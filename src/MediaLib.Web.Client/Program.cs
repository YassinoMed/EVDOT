using MediaLib.Shared.Constants;
using MediaLib.Web.Client;
using MediaLib.Web.Client.Api;
using MediaLib.Web.Client.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

namespace MediaLib.Web.Client;

public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebAssemblyHostBuilder.CreateDefault(args);
        builder.RootComponents.Add<App>("#app");
        builder.RootComponents.Add<HeadOutlet>("head::after");

        builder.Services.AddScoped(_ => new HttpClient
        {
            BaseAddress = new Uri(builder.HostEnvironment.BaseAddress),
        });

        builder.Services.AddAuthorizationCore(options =>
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
        builder.Services.AddScoped<AuthenticationStateProvider, PersistentAuthenticationStateProvider>();
        builder.Services.AddScoped<IBffTransport, BrowserBffTransport>();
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

        await builder.Build().RunAsync();
    }
}
