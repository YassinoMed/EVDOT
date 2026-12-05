namespace MediaLib.Infrastructure;

using System.Security.Claims;
using System.Text;
using MediaLib.Application.Ports;
using MediaLib.Application.Services;
using MediaLib.Infrastructure.Data;
using MediaLib.Infrastructure.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var connectionString = configuration.GetConnectionString("MediaLibDb")
            ?? configuration.GetConnectionString("Default")
            ?? "Data Source=medialib.db";
        var provider = configuration["Database:Provider"];

        services.AddDbContext<AppDbContext>(options =>
        {
            if (string.Equals(provider, "SqlServer", StringComparison.OrdinalIgnoreCase)
                || connectionString.Contains("Server=", StringComparison.OrdinalIgnoreCase))
            {
                options.UseSqlServer(
                    connectionString,
                    sql => sql.EnableRetryOnFailure());
            }
            else
            {
                options.UseSqlite(connectionString);
            }
        });

        services.AddIdentity<AppUser, IdentityRole>(options =>
            {
                options.Password.RequiredLength = 8;
                options.Password.RequireUppercase = true;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                options.User.RequireUniqueEmail = true;
                options.SignIn.RequireConfirmedEmail = false;
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders();

        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddScoped<ITransactionManager, EfTransactionManager>();
        services.AddScoped<IClock, SystemClock>();
        services.AddScoped<ITokenService, JwtTokenService>();
        services.AddScoped<IRefreshTokenStore, EfRefreshTokenStore>();
        services.AddScoped<IUtilisateurRepository, EfUtilisateurRepository>();
        services.AddScoped<ITotpService, TotpService>();
        services.AddScoped<IVerificateurMotDePasseCompromis, VerificateurMotDePasseCompromis>();
        services.AddScoped<ICouvertureStorage, DossierCouvertureStorage>();
        services.AddScoped<ISauvegardeStore, SauvegardeStore>();
        services.AddScoped<IAuditWriter, EfAuditWriter>();

        services.AddHttpClient(
            "Hibp",
            client =>
            {
                client.BaseAddress = new Uri("https://api.pwnedpasswords.com/");
                client.Timeout = TimeSpan.FromSeconds(3);
                client.DefaultRequestHeaders.UserAgent.ParseAdd("MediaLib/1.0");
            });

        services.AddScoped<ILivreService, CatalogueLivreService>();
        services.AddScoped<IAuteurService, AuteurService>();
        services.AddScoped<ICategorieService, CategorieService>();
        services.AddScoped<IEmpruntService, EmpruntService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IAdminService, AdminService>();
        services.AddScoped<IReservationService, ReservationService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IAmendeService, AmendeService>();
        services.AddScoped<IFavoriService, FavoriService>();
        services.AddScoped<IAvisService, AvisService>();
        services.AddScoped<IExemplaireService, ExemplaireService>();
        services.AddScoped<IStatistiquesService, StatistiquesService>();
        services.AddScoped<IRecommandationService, RecommandationService>();
        services.AddScoped<IImportExportService, CsvImportExportService>();
        services.AddScoped<IRapportService, PdfRapportService>();
        services.AddScoped<IJournalAuditService, JournalAuditService>();
        services.AddScoped<ICouvertureService, CouvertureService>();
        services.AddScoped<ISauvegardeService, SauvegardeService>();

        var jwtKey = configuration["Jwt:Key"]
            ?? throw new InvalidOperationException(
                "Jwt:Key est requise (User Secrets ou variable d'environnement).");
        if (Encoding.UTF8.GetByteCount(jwtKey) < 32)
        {
            throw new InvalidOperationException("Jwt:Key doit contenir au moins 256 bits.");
        }

        services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = configuration["Jwt:Issuer"] ?? "MediaLib",
                    ValidAudience = configuration["Jwt:Audience"] ?? "MediaLib",
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = ClaimTypes.NameIdentifier,
                    RoleClaimType = ClaimTypes.Role,
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                };
            });

        return services;
    }

    public static async Task SeedDatabaseAsync(IServiceProvider services, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(services);
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;
        var db = provider.GetRequiredService<AppDbContext>();
        var users = provider.GetRequiredService<UserManager<AppUser>>();
        var roles = provider.GetRequiredService<RoleManager<IdentityRole>>();
        var configuration = provider.GetRequiredService<IConfiguration>();

        if (db.Database.IsSqlite())
        {
            // ADR 0011 : SQLite (développement local) est créé depuis le modèle courant ;
            // la base doit être supprimée lorsque le modèle change.
            await db.Database.EnsureCreatedAsync(ct).ConfigureAwait(false);
            await ActiverFts5Async(db, ct).ConfigureAwait(false);
        }
        else
        {
            await db.Database.MigrateAsync(ct).ConfigureAwait(false);
        }

        await DataSeeder.SeedAsync(db, users, roles, configuration, ct).ConfigureAwait(false);
    }

    /// <summary>
    /// Index plein texte FTS5 (SQLite) entretenu par des triggers, reconstruit au démarrage.
    /// </summary>
    private static async Task ActiverFts5Async(AppDbContext db, CancellationToken ct)
    {
        await db.Database.ExecuteSqlRawAsync(
            """
            CREATE VIRTUAL TABLE IF NOT EXISTS LivresFts USING fts5(
                Titre, Resume, content='Livres', content_rowid='Id');
            CREATE TRIGGER IF NOT EXISTS LivresFts_Ai AFTER INSERT ON Livres BEGIN
                INSERT INTO LivresFts(rowid, Titre, Resume) VALUES (new.Id, new.Titre, new.Resume);
            END;
            CREATE TRIGGER IF NOT EXISTS LivresFts_Ad AFTER DELETE ON Livres BEGIN
                INSERT INTO LivresFts(LivresFts, rowid, Titre, Resume)
                VALUES ('delete', old.Id, old.Titre, old.Resume);
            END;
            CREATE TRIGGER IF NOT EXISTS LivresFts_Au AFTER UPDATE ON Livres BEGIN
                INSERT INTO LivresFts(LivresFts, rowid, Titre, Resume)
                VALUES ('delete', old.Id, old.Titre, old.Resume);
                INSERT INTO LivresFts(rowid, Titre, Resume) VALUES (new.Id, new.Titre, new.Resume);
            END;
            """,
            ct).ConfigureAwait(false);

        await db.Database.ExecuteSqlRawAsync(
            "INSERT INTO LivresFts(LivresFts) VALUES ('rebuild');",
            ct).ConfigureAwait(false);
    }
}
