namespace MediaLib.Application.Ports;

/// <summary>Génération et vérification de codes TOTP (RFC 6238).</summary>
public interface ITotpService
{
    string GenererSecret();
    string GenererUri(string secret, string email, string emetteur);
    bool Verifier(string secret, string code, DateTimeOffset maintenant);
}
