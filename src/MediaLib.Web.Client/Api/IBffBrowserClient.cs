namespace MediaLib.Web.Client.Api;

/// <summary>
/// Opérations d'authentification qui doivent necesariamente être exécutées dans le navigateur
/// afin que le cookie HttpOnly de session soit posé ou expiré.
/// </summary>
public interface IBffBrowserClient
{
    Task<ProfilDto> ConnexionAsync(
        ConnexionRequest demande,
        CancellationToken cancellationToken = default);

    Task InscriptionAsync(
        InscriptionRequest demande,
        CancellationToken cancellationToken = default);

    Task DeconnexionAsync(CancellationToken cancellationToken = default);
}
