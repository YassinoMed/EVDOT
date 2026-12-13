namespace MediaLib.Infrastructure.Services;

using System.Globalization;
using System.Net;
using System.Text;
using MediaLib.Application.Ports;
using MediaLib.Domain.Entities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

/// <summary>
/// Met en forme et expédie une notification métier vers l'adresse e-mail du membre.
/// </summary>
public sealed partial class NotificationEmailDispatcher(
    IUtilisateurRepository utilisateurs,
    IEmailSender emailSender,
    IOptions<SmtpOptions> optionsAccessor,
    ILogger<NotificationEmailDispatcher> logger)
{
    [LoggerMessage(
        Level = LogLevel.Debug,
        Message = "Notification e-mail ignorée : destinataire introuvable ou sans adresse ({Type}).")]
    private partial void LogDestinataireAbsent(TypeNotification type);

    public async Task<bool> EnvoyerAsync(NotificationEmailDemande demande, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(demande);
        if (!optionsAccessor.Value.Enabled)
        {
            return false;
        }

        var utilisateur = await utilisateurs
            .TrouverParIdAsync(demande.UtilisateurId, ct)
            .ConfigureAwait(false);
        if (utilisateur is null || string.IsNullOrWhiteSpace(utilisateur.Email))
        {
            LogDestinataireAbsent(demande.Type);
            return false;
        }

        var message = ConstruireEmail(utilisateur, demande);
        await emailSender.EnvoyerAsync(message, ct).ConfigureAwait(false);
        return true;
    }

    internal static EmailMessage ConstruireEmail(Utilisateur utilisateur, NotificationEmailDemande demande)
    {
        var libelle = LibelleType(demande.Type);
        var nomComplet = $"{utilisateur.Prenom} {utilisateur.Nom}".Trim();
        var salutation = string.IsNullOrWhiteSpace(nomComplet) ? "Bonjour," : $"Bonjour {nomComplet},";

        var texte = new StringBuilder();
        texte.AppendLine(salutation);
        texte.AppendLine();
        texte.AppendLine(CultureInfo.InvariantCulture, $"[{libelle}] {demande.Titre}");
        texte.AppendLine(demande.Message);
        if (!string.IsNullOrWhiteSpace(demande.Lien))
        {
            texte.AppendLine();
            texte.AppendLine(CultureInfo.InvariantCulture, $"Accès direct : {demande.Lien}");
        }

        texte.AppendLine();
        texte.AppendLine("— MediaLib");

        var salutationHtml = WebUtility.HtmlEncode(salutation);
        var libelleHtml = WebUtility.HtmlEncode(libelle);
        var titreHtml = WebUtility.HtmlEncode(demande.Titre);
        var corpsHtml = WebUtility.HtmlEncode(demande.Message);
        var lienHtml = string.IsNullOrWhiteSpace(demande.Lien)
            ? string.Empty
            : $"<p style=\"margin:16px 0 0;font-size:13px;color:#555;\">Rubrique : <code>{WebUtility.HtmlEncode(demande.Lien)}</code></p>";

        var html = $"""
            <!DOCTYPE html>
            <html lang="fr">
            <body style="font-family:system-ui,-apple-system,sans-serif;color:#1b1f23;line-height:1.5;max-width:560px;margin:0 auto;padding:24px;">
              <p style="margin:0 0 12px;font-size:12px;letter-spacing:0.06em;text-transform:uppercase;color:#6366f1;font-weight:600;">{libelleHtml}</p>
              <h2 style="margin:0 0 12px;font-size:20px;">{titreHtml}</h2>
              <p style="margin:0 0 12px;">{salutationHtml}</p>
              <p style="margin:0 0 12px;">{corpsHtml}</p>
              {lienHtml}
              <hr style="border:none;border-top:1px solid #e5e7eb;margin:24px 0 12px;" />
              <p style="margin:0;font-size:12px;color:#6b7280;">MediaLib — Notification automatique</p>
            </body>
            </html>
            """;

        return new EmailMessage(
            utilisateur.Email,
            $"[MediaLib] {demande.Titre}",
            texte.ToString(),
            html);
    }

    private static string LibelleType(TypeNotification type) => type switch
    {
        TypeNotification.ReservationDisponible => "Réservation disponible",
        TypeNotification.ReservationExpiree => "Réservation expirée",
        TypeNotification.EmpruntARendre => "Emprunt à rendre",
        TypeNotification.EmpruntEnRetard => "Emprunt en retard",
        TypeNotification.Amende => "Amende",
        TypeNotification.AvisModere => "Avis modéré",
        _ => "Notification",
    };
}

/// <summary>
/// Travailleur d'arrière-plan consommant la file des notifications pour les relayer par SMTP
/// sans jamais bloquer ou faire échouer les transactions métier en cas d'indisponibilité du relais.
/// </summary>
public sealed partial class NotificationEmailBackgroundService(
    INotificationEmailCanal canal,
    IServiceScopeFactory scopeFactory,
    IOptions<SmtpOptions> optionsAccessor,
    ILogger<NotificationEmailBackgroundService> logger) : BackgroundService
{
    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Relais e-mail des notifications désactivé (Smtp:Enabled=false).")]
    private partial void LogDesactive();

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Échec d'envoi SMTP de la notification {Type} (l'opération métier reste validée).")]
    private partial void LogEchecEnvoi(Exception exception, TypeNotification type);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!optionsAccessor.Value.Enabled)
        {
            LogDesactive();
            return;
        }

        await foreach (var demande in canal.LireToutAsync(stoppingToken).ConfigureAwait(false))
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var dispatcher = scope.ServiceProvider.GetRequiredService<NotificationEmailDispatcher>();
                await dispatcher.EnvoyerAsync(demande, stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                LogEchecEnvoi(exception, demande.Type);
            }
        }
    }
}
