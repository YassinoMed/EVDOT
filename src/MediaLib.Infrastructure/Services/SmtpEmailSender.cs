namespace MediaLib.Infrastructure.Services;

using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using System.Text;
using MediaLib.Application.Ports;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

/// <summary>
/// Implémentation SMTP via <see cref="SmtpClient"/> (BCL .NET, aucune dépendance externe).
/// Ne journalise jamais les mots de passe, adresses complètes ou contenus sensibles.
/// </summary>
public sealed partial class SmtpEmailSender(
    IOptions<SmtpOptions> optionsAccessor,
    ILogger<SmtpEmailSender> logger) : IEmailSender
{
    [LoggerMessage(
        Level = LogLevel.Debug,
        Message = "Envoi SMTP ignoré : relais désactivé ou hôte absent.")]
    private partial void LogSmtpDesactive();

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "E-mail transmis via SMTP ({Host}:{Port}).")]
    private partial void LogEmailEnvoye(string host, int port);

    public async Task EnvoyerAsync(EmailMessage message, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(message);
        if (string.IsNullOrWhiteSpace(message.Destinataire))
        {
            throw new ArgumentException("L'adresse du destinataire est requise.", nameof(message));
        }

        var options = optionsAccessor.Value;
        if (!options.Enabled || string.IsNullOrWhiteSpace(options.Host) || string.IsNullOrWhiteSpace(options.FromAddress))
        {
            LogSmtpDesactive();
            return;
        }

        if (options.Port is < 1 or > 65535)
        {
            throw new InvalidOperationException($"Port SMTP invalide : {options.Port}.");
        }

        using var mail = CreerMailMessage(options, message);
        using var client = CreerSmtpClient(options);
        await client.SendMailAsync(mail, ct).ConfigureAwait(false);
        LogEmailEnvoye(options.Host, options.Port);
    }

    private static MailMessage CreerMailMessage(SmtpOptions options, EmailMessage message)
    {
        var mail = new MailMessage
        {
            From = new MailAddress(options.FromAddress, options.FromName, Encoding.UTF8),
            Subject = message.Sujet,
            SubjectEncoding = Encoding.UTF8,
            Body = message.CorpsTexte,
            BodyEncoding = Encoding.UTF8,
            IsBodyHtml = false,
        };
        mail.To.Add(message.Destinataire);

        if (!string.IsNullOrWhiteSpace(message.CorpsHtml))
        {
            mail.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(
                message.CorpsHtml,
                Encoding.UTF8,
                MediaTypeNames.Text.Html));
        }

        return mail;
    }

    private static SmtpClient CreerSmtpClient(SmtpOptions options)
    {
        var client = new SmtpClient(options.Host, options.Port)
        {
            EnableSsl = options.EnableSsl,
            DeliveryMethod = SmtpDeliveryMethod.Network,
            UseDefaultCredentials = false,
            Timeout = Math.Clamp(options.TimeoutSecondes, 1, 120) * 1000,
        };

        if (!string.IsNullOrWhiteSpace(options.Username))
        {
            client.Credentials = new NetworkCredential(options.Username, options.Password);
        }

        return client;
    }
}
