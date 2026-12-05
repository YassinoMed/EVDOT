namespace MediaLib.Infrastructure.Services;

using System.Globalization;
using System.Security.Cryptography;
using MediaLib.Application.Ports;

/// <summary>Implémentation TOTP RFC 6238 (SHA-1, 6 chiffres, pas de 30 s, tolérance ±1).</summary>
public sealed class TotpService : ITotpService
{
    private const int PasSecondes = 30;
    private const int Chiffres = 6;
    private const int TolerancePas = 1;
    private const string AlphabetBase32 = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    public string GenererSecret()
    {
        var octets = RandomNumberGenerator.GetBytes(20);
        return EncoderBase32(octets);
    }

    public string GenererUri(string secret, string email, string emetteur)
    {
        var libelle = Uri.EscapeDataString($"{emetteur}:{email}");
        var parametres = Uri.EscapeDataString(
            $"secret={secret}&issuer={emetteur}&algorithm=SHA1&digits={Chiffres}&period={PasSecondes}");
        return $"otpauth://totp/{libelle}?{parametres}";
    }

    public bool Verifier(string secret, string code, DateTimeOffset maintenant)
    {
        if (string.IsNullOrWhiteSpace(secret) || string.IsNullOrWhiteSpace(code))
        {
            return false;
        }

        if (code.Length != Chiffres || !code.All(char.IsDigit))
        {
            return false;
        }

        var cle = DecoderBase32(secret.Trim());
        if (cle.Length == 0)
        {
            return false;
        }

        var pas = (long)(maintenant.ToUnixTimeSeconds() / PasSecondes);
        for (var decalage = -TolerancePas; decalage <= TolerancePas; decalage++)
        {
            var candidat = GenererCode(cle, pas + decalage);
            // Comparaison à temps constant pour éviter l'analyse temporelle.
            if (CryptographicOperations.FixedTimeEquals(
                    System.Text.Encoding.ASCII.GetBytes(candidat),
                    System.Text.Encoding.ASCII.GetBytes(code)))
            {
                return true;
            }
        }

        return false;
    }

    private static string GenererCode(byte[] cle, long pas)
    {
        Span<byte> compteur = stackalloc byte[8];
        for (var index = 7; index >= 0; index--)
        {
            compteur[index] = (byte)(pas & 0xFF);
            pas >>= 8;
        }

        Span<byte> empreinte = stackalloc byte[HMACSHA1.HashSizeInBytes];
        // RFC 6238 impose HMAC-SHA1 pour la compatibilité des applications d'authentification.
#pragma warning disable CA5350
        HMACSHA1.HashData(cle, compteur, empreinte);
#pragma warning restore CA5350

        var position = empreinte[^1] & 0x0F;
        var binaire = ((empreinte[position] & 0x7F) << 24)
            | ((empreinte[position + 1] & 0xFF) << 16)
            | ((empreinte[position + 2] & 0xFF) << 8)
            | (empreinte[position + 3] & 0xFF);

        return (binaire % (int)Math.Pow(10, Chiffres))
            .ToString(CultureInfo.InvariantCulture)
            .PadLeft(Chiffres, '0');
    }

    private static string EncoderBase32(byte[] octets)
    {
        var sb = new System.Text.StringBuilder((octets.Length * 8 + 4) / 5);
        var tampon = 0;
        var bits = 0;
        foreach (var octet in octets)
        {
            tampon = (tampon << 8) | octet;
            bits += 8;
            while (bits >= 5)
            {
                sb.Append(AlphabetBase32[(tampon >> (bits - 5)) & 0x1F]);
                bits -= 5;
            }
        }

        if (bits > 0)
        {
            sb.Append(AlphabetBase32[(tampon << (5 - bits)) & 0x1F]);
        }

        return sb.ToString();
    }

    private static byte[] DecoderBase32(string secret)
    {
        var bitsRestants = 0;
        var tampon = 0;
        var sortie = new List<byte>(secret.Length * 5 / 8);

        foreach (var caractere in secret.ToUpperInvariant())
        {
            var valeur = AlphabetBase32.IndexOf(caractere);
            if (valeur < 0)
            {
                continue;
            }

            tampon = (tampon << 5) | valeur;
            bitsRestants += 5;
            if (bitsRestants >= 8)
            {
                sortie.Add((byte)((tampon >> (bitsRestants - 8)) & 0xFF));
                bitsRestants -= 8;
            }
        }

        return [.. sortie];
    }
}
