namespace MediaLib.Shared.Dto;

/// <summary>Notification exposée à son destinataire.</summary>
public sealed record NotificationDto(
    int Id,
    string Type,
    string Titre,
    string Message,
    string? Lien,
    DateTimeOffset DateCreation,
    DateTimeOffset? DateLecture);

/// <summary>Compteur de notifications non lues.</summary>
public sealed record NotificationCompteDto(int NonLues, int Total);
