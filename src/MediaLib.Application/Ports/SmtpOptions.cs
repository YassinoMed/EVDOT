namespace MediaLib.Application.Ports;

/// <summary>
/// Options de configuration du relais SMTP. Le mot de passe ne doit jamais figurer
/// dans le dépôt (User Secrets <c>Smtp:Password</c> ou variable d'environnement
/// <c>Smtp__Password</c>).
/// </summary>
public sealed class SmtpOptions
{
    public const string SectionName = "Smtp";

    /// <summary>Active l'envoi effectif d'e-mails via SMTP.</summary>
    public bool Enabled { get; init; }

    public string Host { get; init; } = "localhost";

    public int Port { get; init; } = 1025;

    /// <summary>Active TLS/STARTTLS (à activer en production avec un relais authentifié).</summary>
    public bool EnableSsl { get; init; }

    public string Username { get; init; } = string.Empty;

    public string Password { get; init; } = string.Empty;

    public string FromAddress { get; init; } = "noreply@medialib.local";

    public string FromName { get; init; } = "MediaLib";

    public int TimeoutSecondes { get; init; } = 10;
}
