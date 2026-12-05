namespace MediaLib.Infrastructure.Services;

using MediaLib.Application.Ports;

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
