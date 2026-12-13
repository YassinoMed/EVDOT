namespace MediaLib.Web.Client.Components.Assistant;

/// <summary>
/// Politique de liens des citations. Seules les routes existantes et les URLs
/// http(s) absolues sont cliquables ; tout le reste reste du texte.
/// </summary>
public static class AssistantLinkPolicy
{
    private const string PrefixeLivre = "/livres/";

    public static string? Resoudre(AssistantCitationDto citation)
    {
        ArgumentNullException.ThrowIfNull(citation);
        return Resoudre(citation.Url);
    }

    public static string? Resoudre(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return null;
        }

        var candidate = url.Trim();
        if (candidate.Length == 0 || candidate.Any(char.IsControl))
        {
            return null;
        }

        if (candidate.StartsWith(PrefixeLivre, StringComparison.Ordinal)
            && candidate.Length > PrefixeLivre.Length
            && candidate[PrefixeLivre.Length..].All(char.IsAsciiDigit))
        {
            return candidate;
        }

        if (Uri.TryCreate(candidate, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp))
        {
            return uri.ToString();
        }

        return null;
    }

    public static bool EstExterne(string url) =>
        url.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
        || url.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
}
