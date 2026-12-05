namespace MediaLib.Application.Ports;

/// <summary>
/// Horloge injectable (pas de DateTime.UtcNow direct — standards de code).
/// </summary>
public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
