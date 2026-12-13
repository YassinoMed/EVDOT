namespace MediaLib.Infrastructure.Externes;

using MediaLib.Application.Ports;
using Microsoft.Extensions.Caching.Memory;

/// <summary>
/// État OAuth en mémoire (usage unique, durée de vie courte). Suffisant pour le
/// monolithe mono-instance actuel ; à remplacer par un store distribué si
/// l'application passe en multi-instances (ADR 0020).
/// </summary>
public sealed class MemoireEtatOauthStore(IMemoryCache cache) : IEtatOauthStore
{
    public Task EnregistrerAsync(string etat, EtatOauth etatOauth, CancellationToken ct = default)
    {
        cache.Set(Cle(etat), etatOauth, etatOauth.Expire);
        return Task.CompletedTask;
    }

    public Task<EtatOauth?> ConsommerAsync(string etat, CancellationToken ct = default)
    {
        if (!cache.TryGetValue(Cle(etat), out EtatOauth? valeur))
        {
            return Task.FromResult<EtatOauth?>(null);
        }

        cache.Remove(Cle(etat));
        if (valeur is null || valeur.Expire <= DateTimeOffset.UtcNow)
        {
            return Task.FromResult<EtatOauth?>(null);
        }

        return Task.FromResult<EtatOauth?>(valeur);
    }

    private static string Cle(string etat) => $"oauth-etat:{etat}";
}
