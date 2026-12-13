namespace MediaLib.Infrastructure;

using System.Security.Claims;
using System.Text;
using MediaLib.Application.Assistant;
using MediaLib.Application.Ports;
using MediaLib.Application.Recommendations;
using MediaLib.Application.Services;
using MediaLib.Application.Services.AuthExternes;
using MediaLib.Application.Workflows;
using MediaLib.Infrastructure.Assistant;
using MediaLib.Infrastructure.Data;
using MediaLib.Infrastructure.Externes;
using MediaLib.Infrastructure.Services;
using MediaLib.Infrastructure.Workflows;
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
            })
            .AddStandardResilienceHandler();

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

        var assistant = configuration.GetSection("Assistant").Get<AssistantOptions>() ?? new AssistantOptions();
        services.AddSingleton(assistant);
        // Les fournisseurs (Gemini/NVIDIA) lisent IOptions<AssistantOptions> : il faut binder
        // la section « Assistant », sinon ils voient toujours les valeurs par défaut (clés vides).
        services.Configure<AssistantOptions>(configuration.GetSection("Assistant"));
        services.AddHttpClient(
            "AssistantGemini",
            client =>
            {
                // Comme pour NVIDIA, le slash final préserve le segment « v1beta »
                // lors de la résolution des chemins relatifs « models/... ».
                client.BaseAddress = new Uri(assistant.GeminiBaseUrl.TrimEnd('/') + "/", UriKind.Absolute);
                client.Timeout = TimeSpan.FromSeconds(assistant.DelaiFournisseurSecondes);
            })
            .AddStandardResilienceHandler();
        services.AddHttpClient(
            "AssistantNvidia",
            client =>
            {
                // Un slash final est indispensable : sans lui, System.Uri supprime le segment
                // « v1 » lors de la résolution du chemin relatif « chat/completions ».
                client.BaseAddress = new Uri(assistant.NvidiaBaseUrl.TrimEnd('/') + "/", UriKind.Absolute);
                client.Timeout = TimeSpan.FromSeconds(assistant.DelaiFournisseurSecondes);
            })
            .AddStandardResilienceHandler();
        services.AddKeyedSingleton<IChatCompletionProvider, GeminiChatProvider>("gemini");
        services.AddKeyedSingleton<IChatCompletionProvider, NvidiaChatProvider>("nvidia");
        services.AddSingleton<IChatCompletionProvider, AssistantProviderRouter>();
        // Embeddings : Gemini primaire, NVIDIA NIM de secours (ADR 0017) — même pattern que le chat.
        services.AddKeyedSingleton<IEmbeddingProvider, GeminiEmbeddingProvider>("gemini");
        services.AddKeyedSingleton<IEmbeddingProvider, NvidiaEmbeddingProvider>("nvidia");
        services.AddSingleton<IEmbeddingProvider, AssistantEmbeddingRouter>();
        services.AddScoped<IAssistantConversationStore, EfAssistantConversationStore>();
        services.AddScoped<IAssistantIndexStore, EfAssistantIndexStore>();
        services.AddScoped<IAssistantReportStore, EfAssistantReportStore>();
        services.AddScoped<IAssistantMetricsStore, EfAssistantMetricsStore>();
        services.AddScoped<IAssistantContextBuilder, AssistantContextBuilder>();
        services.AddScoped<IAssistantIndexer, AssistantIndexer>();
        services.AddScoped<IAssistantService, AssistantService>();

        // Recommandations hybrides (ADR 0018) : réutilisent l'index assistant (aucun nouveau stockage).
        services.Configure<RecommandationOptions>(configuration.GetSection(RecommandationOptions.SectionName));
        services.AddSingleton(sp => sp
            .GetRequiredService<Microsoft.Extensions.Options.IOptions<RecommandationOptions>>().Value);
        services.AddScoped<IRecommandationAvanceeService, RecommandationAvanceeService>();

        // MediaLib 3.0 — Workflows (ADR 0019) : définitions, runs, approvals, outbox.
        services.Configure<WorkflowOptions>(configuration.GetSection("Workflows"));
        services.AddScoped<IWorkflowStore, EfWorkflowStore>();
        services.AddScoped<IWorkflowRunStore, EfWorkflowRunStore>();
        services.AddScoped<IWorkflowApprovalStore, EfWorkflowApprovalStore>();
        services.AddScoped<IOutboxStore, EfOutboxStore>();
        services.AddScoped<IWorkflowValidator, WorkflowValidator>();
        services.AddScoped<IWorkflowRunner, WorkflowRunner>();
        services.AddScoped<IWorkflowAdminService, WorkflowAdminService>();
        services.AddHostedService<OutboxWorkflowDispatcher>();

        // Relais SMTP pour les notifications métier (Mailpit en dev, User Secrets en prod).
        services.Configure<SmtpOptions>(configuration.GetSection(SmtpOptions.SectionName));
        services.AddSingleton<IEmailSender, SmtpEmailSender>();
        services.AddSingleton<INotificationEmailCanal, NotificationEmailCanal>();
        services.AddScoped<NotificationEmailDispatcher>();
        services.AddHostedService<NotificationEmailBackgroundService>();

        // Authentification sociale (ADR 0020, Phase 4.5) : Google OIDC + GitHub OAuth.
        services.Configure<OptionsExternes>(configuration.GetSection(OptionsExternes.SectionName));
        services.AddMemoryCache();
        services.AddSingleton<IEtatOauthStore, MemoireEtatOauthStore>();
        services.AddScoped<IFournisseursExternes, FournisseursExternes>();
        services.AddScoped<IAuthentificationExterneService, AuthentificationExterneService>();
        services.AddHttpClient(
            "ExterneGoogle",
            client => client.BaseAddress = new Uri("https://accounts.google.com/"));
        services.AddHttpClient(
            "ExterneGithub",
            client => client.BaseAddress = new Uri("https://github.com/"));
        services.AddHttpClient(
            "ExterneGithubApi",
            client => client.BaseAddress = new Uri("https://api.github.com/"));
        services.AddScoped<IAdminAssistantService, AdminAssistantService>();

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

        // Tables assistant ajoutées de manière non destructive aux bases existantes.
        await AssistantSchemaInitializer.EnsureAsync(db, ct).ConfigureAwait(false);
        // TODO: RecommendationSchemaInitializer n'est pas encore implémenté (ADR 0018, reporté en 2b).
        // await RecommendationSchemaInitializer.EnsureAsync(db, ct).ConfigureAwait(false);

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
