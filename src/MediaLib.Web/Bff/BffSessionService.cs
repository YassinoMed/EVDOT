using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MediaLib.Shared.Dto;
using Microsoft.Extensions.Caching.Distributed;

namespace MediaLib.Web.Bff;

public sealed class BffSessionService(
    IDistributedCache cache,
    IHttpClientFactory httpClientFactory)
{
    private const string CachePrefix = "medialib:bff:session:";
    private const string HttpClientName = "MediaLibApi";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly ConcurrentDictionary<string, SemaphoreSlim> _refreshGates = new(StringComparer.Ordinal);

    public async Task<string> CreateAsync(
        TokenResponse tokens,
        ProfilDto profil,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(tokens);
        ArgumentNullException.ThrowIfNull(profil);

        var sessionId = CreateOpaqueId();
        var session = new BffSession(tokens, profil);
        await StoreAsync(sessionId, session, cancellationToken);
        return sessionId;
    }

    public async Task<BffSession?> GetAsync(
        string? sessionId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
        {
            return null;
        }

        var bytes = await cache.GetAsync(CacheKey(sessionId), cancellationToken);
        if (bytes is null || bytes.Length == 0)
        {
            return null;
        }

        try
        {
            var session = JsonSerializer.Deserialize<BffSession>(bytes, JsonOptions);
            if (session is null || session.Tokens.RefreshTokenExpiration <= DateTimeOffset.UtcNow)
            {
                await RemoveAsync(sessionId, cancellationToken);
                return null;
            }

            return session;
        }
        catch (JsonException)
        {
            await RemoveAsync(sessionId, cancellationToken);
            return null;
        }
    }

    public async Task<string?> GetAccessTokenAsync(
        string? sessionId,
        CancellationToken cancellationToken)
    {
        var session = await GetAsync(sessionId, cancellationToken);
        if (session is null)
        {
            return null;
        }

        if (session.Tokens.AccessTokenExpiration > DateTimeOffset.UtcNow.AddMinutes(1))
        {
            return session.Tokens.AccessToken;
        }

        return await RefreshAsync(sessionId, force: false, cancellationToken);
    }

    public async Task<string?> RefreshAsync(
        string? sessionId,
        bool force,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
        {
            return null;
        }

        var gate = _refreshGates.GetOrAdd(sessionId, static _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken);
        try
        {
            var session = await GetAsync(sessionId, cancellationToken);
            if (session is null)
            {
                return null;
            }

            if (!force && session.Tokens.AccessTokenExpiration > DateTimeOffset.UtcNow.AddMinutes(1))
            {
                return session.Tokens.AccessToken;
            }

            var client = httpClientFactory.CreateClient(HttpClientName);
            using var response = await client.PostAsJsonAsync(
                "/api/auth/refresh",
                new RefreshTokenRequest { RefreshToken = session.Tokens.RefreshToken },
                JsonOptions,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                await RemoveAsync(sessionId, cancellationToken);
                return null;
            }

            var tokens = await response.Content.ReadFromJsonAsync<TokenResponse>(JsonOptions, cancellationToken);
            if (tokens is null)
            {
                await RemoveAsync(sessionId, cancellationToken);
                return null;
            }

            var refreshed = session with { Tokens = tokens };
            await StoreAsync(sessionId, refreshed, cancellationToken);
            return tokens.AccessToken;
        }
        catch (HttpRequestException)
        {
            return null;
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return null;
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task RemoveAsync(
        string? sessionId,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(sessionId))
        {
            await cache.RemoveAsync(CacheKey(sessionId), cancellationToken);
        }
    }

    /// <summary>Met à jour le profil mis en cache dans la session (ex. après modification des infos).</summary>
    public async Task UpdateProfileAsync(
        string? sessionId,
        ProfilDto profil,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(profil);
        if (string.IsNullOrWhiteSpace(sessionId))
        {
            return;
        }

        var session = await GetAsync(sessionId, cancellationToken);
        if (session is null)
        {
            return;
        }

        await StoreAsync(sessionId, session with { Profile = profil }, cancellationToken);
    }

    private async Task StoreAsync(
        string sessionId,
        BffSession session,
        CancellationToken cancellationToken)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(session, JsonOptions);
        var expiration = session.Tokens.RefreshTokenExpiration > DateTimeOffset.UtcNow
            ? session.Tokens.RefreshTokenExpiration
            : DateTimeOffset.UtcNow.AddMinutes(1);

        await cache.SetAsync(
            CacheKey(sessionId),
            bytes,
            new DistributedCacheEntryOptions { AbsoluteExpiration = expiration },
            cancellationToken);
    }

    private static string CacheKey(string sessionId) => $"{CachePrefix}{sessionId}";

    private static string CreateOpaqueId()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        return Convert.ToBase64String(bytes)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
    }
}

public sealed record BffSession(TokenResponse Tokens, ProfilDto Profile);
