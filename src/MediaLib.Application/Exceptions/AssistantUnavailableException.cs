namespace MediaLib.Application.Exceptions;

/// <summary>
/// Tous les fournisseurs de génération sont indisponibles : l'API traduit
/// cette exception en ProblemDetails 503 (assistant-indisponible).
/// </summary>
public sealed class AssistantUnavailableException : Exception
{
    public AssistantUnavailableException()
        : base("Aucun fournisseur d'assistant n'est disponible.")
    {
    }

    public AssistantUnavailableException(Exception innerException)
        : base("Aucun fournisseur d'assistant n'est disponible.", innerException)
    {
    }
}
