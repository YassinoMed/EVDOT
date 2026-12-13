namespace MediaLib.Infrastructure.Services;

using System.Threading.Channels;
using MediaLib.Domain.Entities;

/// <summary>Notification persistée à relayer par e-mail après validation de la sauvegarde.</summary>
public sealed record NotificationEmailDemande(
    string UtilisateurId,
    TypeNotification Type,
    string Titre,
    string Message,
    string? Lien);

/// <summary>Canal asynchrone borné découplant la transaction métier de l'envoi SMTP.</summary>
public interface INotificationEmailCanal
{
    void Enfiler(NotificationEmailDemande demande);

    IAsyncEnumerable<NotificationEmailDemande> LireToutAsync(CancellationToken ct = default);
}

public sealed class NotificationEmailCanal : INotificationEmailCanal
{
    private readonly Channel<NotificationEmailDemande> _canal = Channel.CreateBounded<NotificationEmailDemande>(
        new BoundedChannelOptions(500)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
            SingleWriter = false,
        });

    public void Enfiler(NotificationEmailDemande demande)
    {
        ArgumentNullException.ThrowIfNull(demande);
        _canal.Writer.TryWrite(demande);
    }

    public IAsyncEnumerable<NotificationEmailDemande> LireToutAsync(CancellationToken ct = default) =>
        _canal.Reader.ReadAllAsync(ct);
}
