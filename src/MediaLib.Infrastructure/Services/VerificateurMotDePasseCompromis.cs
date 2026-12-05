namespace MediaLib.Infrastructure.Services;

using System.Security.Cryptography;
using System.Text;
using MediaLib.Application.Ports;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

/// <summary>
/// Vérification k-anonymat HIBP : seul le préfixe SHA-1 (5 caractères) est transmis.
/// La vérification échoue ouverte (fail-open) si le service est injoignable.
/// </summary>
public sealed class VerificateurMotDePasseCompromis : IVerificateurMotDePasseCompromis
{
    private const string SuffixeRange = "range/";
    private const int LongueurPrefixe = 5;

    private readonly IHttpClientFactory _fabrique;
    private readonly ILogger<VerificateurMotDePasseCompromis> _logger;
    private readonly bool _active;

    public VerificateurMotDePasseCompromis(
        IHttpClientFactory fabrique,
        ILogger<VerificateurMotDePasseCompromis> logger,
        IConfiguration configuration)
    {
        _fabrique = fabrique;
        _logger = logger;
        _active = configuration.GetValue("Securite:Hibp:Enabled", defaultValue: true);
    }

    public async Task<bool> EstCompromisAsync(string motDePasse, CancellationToken ct = default)
    {
        if (!_active || string.IsNullOrEmpty(motDePasse))
        {
            return false;
        }

        // HIBP compare des empreintes SHA-1 : c'est le protocole officiel (k-anonymat).
#pragma warning disable CA5350
        var empreinte = Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(motDePasse)));
#pragma warning restore CA5350
        var prefixe = empreinte[..LongueurPrefixe];
        var suffixe = empreinte[LongueurPrefixe..];

        try
        {
            var client = _fabrique.CreateClient("Hibp");
            using var response = await client
                .GetAsync($"{SuffixeRange}{prefixe}", HttpCompletionOption.ResponseHeadersRead, ct)
                .ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                return false;
            }

            await using var flux = await response.Content
                .ReadAsStreamAsync(ct)
                .ConfigureAwait(false);
            using var lecteur = new StreamReader(flux);
            while (await lecteur.ReadLineAsync(ct).ConfigureAwait(false) is { } ligne)
            {
                var morceaux = ligne.Split(':');
                if (morceaux.Length == 2
                    && morceaux[0].Trim().Equals(suffixe, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
        catch (HttpRequestException exception)
        {
            _logger.LogHibpIndisponible(exception);
            return false;
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            _logger.LogHibpTropLent();
            return false;
        }
    }
}

internal static partial class VerificateurMotDePasseCompromisLog
{
    [LoggerMessage(Level = LogLevel.Warning, Message = "HIBP injoignable : vérification de fuite ignorée.")]
    public static partial void LogHibpIndisponible(this ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "HIBP trop lent : vérification de fuite ignorée.")]
    public static partial void LogHibpTropLent(this ILogger logger);
}
