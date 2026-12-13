using System.Diagnostics;
using System.Security.Claims;
using System.Threading.RateLimiting;
using MediaLib.Api.Features.Admin;
using MediaLib.Api.Features.Amendes;
using MediaLib.Api.Features.Assistant;
using MediaLib.Api.Features.Auteurs;
using MediaLib.Api.Features.Auth;
using MediaLib.Api.Features.Avis;
using MediaLib.Api.Features.Categories;
using MediaLib.Api.Features.Compte;
using MediaLib.Api.Features.Emprunts;
using MediaLib.Api.Features.Exemplaires;
using MediaLib.Api.Features.Favoris;
using MediaLib.Api.Features.JournalAudit;
using MediaLib.Api.Features.Livres;
using MediaLib.Api.Features.Notifications;
using MediaLib.Api.Features.Rapports;
using MediaLib.Api.Features.Recommendations;
using MediaLib.Api.Features.Reservations;
using MediaLib.Api.Features.Statistiques;
using MediaLib.Api.Infrastructure;
using MediaLib.Application.Ports;
using MediaLib.Application.Services;
using MediaLib.Domain;
using MediaLib.Infrastructure;
using MediaLib.Shared.Constants;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Caching.Hybrid;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Scalar.AspNetCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// E6-1 : logs structurés Serilog (config dans appsettings.json "Serilog"),
// TraceId corrélé via FromLogContext + ReadFrom.Services.
builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddValidation();
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Instance ??= context.HttpContext.Request.Path;
        context.ProblemDetails.Extensions["traceId"] =
            Activity.Current?.Id ?? context.HttpContext.TraceIdentifier;
    };
});
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder(JwtBearerDefaults.AuthenticationScheme)
        .RequireAuthenticatedUser()
        .Build();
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

builder.Services.PostConfigure<JwtBearerOptions>(
    JwtBearerDefaults.AuthenticationScheme,
    options =>
    {
        options.Events = new JwtBearerEvents
        {
            OnChallenge = async context =>
            {
                context.HandleResponse();
                var resultat = ErreurMetier.NonAuthentifie.Problem(context.HttpContext);
                await resultat.ExecuteAsync(context.HttpContext).ConfigureAwait(false);
            },
            OnForbidden = async context =>
            {
                var resultat = ErreurMetier.AccesInterdit.Problem(context.HttpContext);
                await resultat.ExecuteAsync(context.HttpContext).ConfigureAwait(false);
            },
        };
    });

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        var erreur = new ErreurMetier(
            "limite-de-taux",
            "Limite de taux atteinte",
            "Trop de requêtes ont été envoyées. Réessayez plus tard.",
            StatusCodes.Status429TooManyRequests);
        var resultat = erreur.Problem(context.HttpContext);
        await resultat.ExecuteAsync(context.HttpContext).ConfigureAwait(false);
    };
    options.AddPolicy("auth", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "inconnu",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true,
            }));
    options.AddPolicy("assistant", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            $"assistant:{httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? httpContext.Connection.RemoteIpAddress?.ToString() ?? "inconnu"}",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 20,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true,
            }));
    options.AddPolicy("assistant-admin", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            $"assistant-admin:{httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? httpContext.Connection.RemoteIpAddress?.ToString() ?? "inconnu"}",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true,
            }));
});

builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database");
builder.Services.AddHybridCache(); // ADR 0019 : cache de lecture du catalogue
builder.Services.AddOpenApi();

// Observabilité : traces et métriques OTLP (activées si Observabilite:Otlp:Endpoint est défini).
var endpointOtlp = builder.Configuration["Observabilite:Otlp:Endpoint"];
builder.Services
    .AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService("MediaLib.Api"))
    .WithTracing(traces => traces
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddSource("MediaLib.Api"))
    .WithMetrics(metrics => metrics
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddRuntimeInstrumentation()
        .AddMeter("MediaLib.Assistant")
        .AddMeter("MediaLib.Recommendations")
        .AddMeter("MediaLib.Workflows"));

if (!string.IsNullOrWhiteSpace(endpointOtlp))
{
    builder.Services.Configure<OpenTelemetry.Exporter.OtlpExporterOptions>(
        options => options.Endpoint = new Uri(endpointOtlp));
    builder.Services.AddOpenTelemetry().WithTracing(traces => traces.AddOtlpExporter());
    builder.Services.AddOpenTelemetry().WithMetrics(metrics => metrics.AddOtlpExporter());
}

var app = builder.Build();

app.UseExceptionHandler();
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    context.Response.Headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
    context.Response.Headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'";
    if (context.Request.Path.StartsWithSegments("/api/auth"))
    {
        context.Response.Headers["Cache-Control"] = "no-store";
    }

    await next().ConfigureAwait(false);

    // ADR 0019 : toute écriture /api réussie invalide le cache du catalogue
    // (tag partagé), pour que la liste reflète immédiatement la mutation.
    if (!HttpMethods.IsGet(context.Request.Method)
        && context.Request.Path.StartsWithSegments("/api")
        && context.Response.StatusCode is >= 200 and < 400)
    {
        var cache = context.RequestServices.GetService<HybridCache>();
        if (cache is not null)
        {
            await cache.RemoveByTagAsync(CacheCatalogue.Tag, context.RequestAborted)
                .ConfigureAwait(false);
        }
    }
});

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.UseAuditing();

app.MapLivresEndpoints();
app.MapAuteursEndpoints();
app.MapCategoriesEndpoints();
app.MapEmpruntsEndpoints();
app.MapReservationsEndpoints();
app.MapNotificationsEndpoints();
app.MapAmendesEndpoints();
app.MapFavorisEndpoints();
app.MapAvisEndpoints();
app.MapExemplairesEndpoints();
app.MapStatistiquesEndpoints();
app.MapRapportsEndpoints();
app.MapAuthEndpoints().RequireRateLimiting("auth");
app.MapCompteSecuriteEndpoints();
app.MapCompteProfilEndpoints();
app.MapAdminEndpoints();
app.MapJournalAuditEndpoints();
app.MapMaintenanceEndpoints();
app.MapAssistantEndpoints();
app.MapAdminAssistantEndpoints();
app.MapRecommandationsEndpoints();
app.MapAuthExternesEndpoints();

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false,
    ResponseWriter = HealthResponseWriter.WriteAsync,
}).AllowAnonymous();
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = registration => registration.Name == "database",
    ResponseWriter = HealthResponseWriter.WriteAsync,
}).AllowAnonymous();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    app.MapScalarApiReference().AllowAnonymous();
    await InfrastructureServiceCollectionExtensions
        .SeedDatabaseAsync(app.Services)
        .ConfigureAwait(false);
}

app.Run();

public partial class Program;
