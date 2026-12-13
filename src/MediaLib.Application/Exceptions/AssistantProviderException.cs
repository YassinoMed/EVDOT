namespace MediaLib.Application.Exceptions;

/// <summary>
/// Échec d'un fournisseur d'IA (HTTP, quota, contenu bloqué, configuration).
/// Le message ne doit jamais contenir de clé API ni l'URL signée.
/// </summary>
public sealed class AssistantProviderException : Exception
{
    public AssistantProviderException(string message)
        : base(message)
    {
    }

    public AssistantProviderException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
