namespace MediaLib.Application.Services;

using MediaLib.Application.Ports;
using MediaLib.Domain;

public sealed class CouvertureService : ICouvertureService
{
    private const long TailleMaxOctets = 2 * 1024 * 1024;
    private const int LongueurSignature = 12;

    private readonly IUnitOfWork _uow;
    private readonly ICouvertureStorage _storage;

    public CouvertureService(IUnitOfWork uow, ICouvertureStorage storage)
    {
        _uow = uow;
        _storage = storage;
    }

    public async Task<Resultat<string>> TeleverserAsync(
        int livreId,
        Stream contenu,
        string? contentType,
        long longueur,
        CancellationToken ct = default)
    {
        if (longueur is < 1 or > TailleMaxOctets)
        {
            return Resultat<string>.Echec(ErreursMetier.FichierInvalide);
        }

        var (extensionValide, extension) = ValiderType(contentType);
        if (!extensionValide)
        {
            return Resultat<string>.Echec(ErreursMetier.FichierInvalide);
        }

        var enTete = new byte[LongueurSignature];
        var lus = await LireEnTeteAsync(contenu, enTete, ct).ConfigureAwait(false);
        if (lus == 0)
        {
            return Resultat<string>.Echec(ErreursMetier.FichierInvalide);
        }

        var signature = DetecterExtension(enTete, lus);
        if (signature is null || signature != extension)
        {
            return Resultat<string>.Echec(ErreursMetier.FichierInvalide);
        }

        if (await _uow.Livres.TrouverParIdAsync(livreId, ct).ConfigureAwait(false) is null)
        {
            return Resultat<string>.Echec(ErreurMetier.LivreIntrouvable);
        }

        if (contenu.CanSeek)
        {
            contenu.Seek(0, SeekOrigin.Begin);
        }

        var url = await _storage.EnregistrerAsync(livreId, contenu, extension, ct).ConfigureAwait(false);
        var livre = await _uow.Livres.TrouverParIdAsync(livreId, ct).ConfigureAwait(false);
        livre!.DefinirCouverture(url);
        await _uow.EnregistrerAsync(ct).ConfigureAwait(false);
        return Resultat<string>.Succes(url);
    }

    public Task<(Stream Contenu, string ContentType)?> LireAsync(
        int livreId,
        CancellationToken ct = default) => _storage.LireAsync(livreId, ct);

    public async Task<Resultat<bool>> SupprimerAsync(int livreId, CancellationToken ct = default)
    {
        var livre = await _uow.Livres.TrouverParIdAsync(livreId, ct).ConfigureAwait(false);
        if (livre is null)
        {
            return Resultat<bool>.Echec(ErreurMetier.LivreIntrouvable);
        }

        await _storage.SupprimerAsync(livreId, ct).ConfigureAwait(false);
        livre.DefinirCouverture(null);
        await _uow.EnregistrerAsync(ct).ConfigureAwait(false);
        return Resultat<bool>.Succes(true);
    }

    private static (bool Valide, string Extension) ValiderType(string? contentType) =>
        contentType switch
        {
            "image/jpeg" or "image/jpg" => (true, "jpg"),
            "image/png" => (true, "png"),
            "image/webp" => (true, "webp"),
            _ => (false, string.Empty),
        };

    private static async Task<int> LireEnTeteAsync(Stream contenu, byte[] tampon, CancellationToken ct)
    {
        var lus = 0;
        while (lus < tampon.Length)
        {
            var n = await contenu
                .ReadAsync(tampon.AsMemory(lus, tampon.Length - lus), ct)
                .ConfigureAwait(false);
            if (n == 0)
            {
                break;
            }

            lus += n;
        }

        return lus;
    }

    private static string? DetecterExtension(byte[] enTete, int lus)
    {
        if (lus >= 3 && enTete[0] == 0xFF && enTete[1] == 0xD8 && enTete[2] == 0xFF)
        {
            return "jpg";
        }

        if (lus >= 8
            && enTete[0] == 0x89 && enTete[1] == 0x50
            && enTete[2] == 0x4E && enTete[3] == 0x47)
        {
            return "png";
        }

        if (lus >= 12
            && enTete[0] == 0x52 && enTete[1] == 0x49 && enTete[2] == 0x46 && enTete[3] == 0x46
            && enTete[8] == 0x57 && enTete[9] == 0x45 && enTete[10] == 0x42 && enTete[11] == 0x50)
        {
            return "webp";
        }

        return null;
    }
}
