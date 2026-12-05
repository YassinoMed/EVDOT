namespace MediaLib.Application.Exceptions;

/// <summary>
/// Lever par l'infrastructure quand un conflit de concurrence EF Core ne peut pas être résolu après réessai.
/// </summary>
public sealed class ConcurrencyException : Exception
{
    public ConcurrencyException()
        : base("Conflit de concurrence.")
    {
    }

    public ConcurrencyException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
