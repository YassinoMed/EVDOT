namespace MediaLib.Api;

/// <summary>Configuration JWT (issu des secrets, jamais en dur).</summary>
public class JwtOptions
{
    public const string Section = "Jwt";

    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = "medialib";
    public string Audience { get; set; } = "medialib-api";
}
