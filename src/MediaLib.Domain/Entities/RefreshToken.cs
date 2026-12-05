namespace MediaLib.Domain.Entities;

/// <summary>
/// Jetton de refresh stocké haché, avec famille et rotation (ADR 0004).
/// </summary>
public sealed class RefreshToken
{
    private RefreshToken()
    {
    }

    public RefreshToken(
        Guid id,
        string utilisateurId,
        string tokenHash,
        DateTimeOffset expire,
        Guid famille)
    {
        Id = id;
        UtilisateurId = utilisateurId;
        TokenHash = tokenHash;
        Expire = expire;
        Revoque = null;
        Famille = famille;
    }

    public Guid Id { get; private set; }
    public string UtilisateurId { get; private set; } = string.Empty;
    public string TokenHash { get; private set; } = string.Empty;
    public DateTimeOffset Expire { get; private set; }
    public DateTimeOffset? Revoque { get; private set; }
    public Guid Famille { get; private set; }

    public bool EstValide(DateTimeOffset maintenant) => Revoque is null && Expire > maintenant;

    public void Revoquer(DateTimeOffset dateRevoc)
    {
        Revoque = dateRevoc;
    }

    public void RevoquerFamille(DateTimeOffset dateRevoc)
    {
        Revoque = dateRevoc;
    }
}
