namespace MediaLib.Application.Ports;

/// <summary>
/// Abstraction du hachage de mots de passe (implémentée par ASP.NET Identity côté infrastructure).
/// </summary>
public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string hashedPassword, string providedPassword);
}
