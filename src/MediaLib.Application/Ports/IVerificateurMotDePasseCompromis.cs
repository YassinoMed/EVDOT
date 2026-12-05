namespace MediaLib.Application.Ports;

/// <summary>
/// Vérifie si un mot de passe apparaît dans une fuite connue, sans transmettre
/// le mot de passe (k-anonymat HIBP).
/// </summary>
public interface IVerificateurMotDePasseCompromis
{
    Task<bool> EstCompromisAsync(string motDePasse, CancellationToken ct = default);
}
