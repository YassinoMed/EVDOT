namespace MediaLib.Application.Ports;

/// <summary>Message électronique prêt à être transmis par le port d'envoi.</summary>
public sealed record EmailMessage(
    string Destinataire,
    string Sujet,
    string CorpsTexte,
    string? CorpsHtml = null);

/// <summary>Port d'envoi d'e-mails (SMTP ou implémentation factice en test).</summary>
public interface IEmailSender
{
    Task EnvoyerAsync(EmailMessage message, CancellationToken ct = default);
}
