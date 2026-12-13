namespace MediaLib.Application.Services;

using System.Security.Cryptography;
using System.Text;
using MediaLib.Application.Exceptions;
using MediaLib.Application.Ports;
using MediaLib.Domain;
using MediaLib.Domain.Entities;
using MediaLib.Shared.Constants;
using MediaLib.Shared.Dto;

public sealed class AuthService : IAuthService
{
    private readonly IUtilisateurRepository _utilisateurs;
    private readonly ITokenService _tokenService;
    private readonly IRefreshTokenStore _refreshTokens;
    private readonly IVerificateurMotDePasseCompromis _compromis;
    private readonly ITotpService _totp;
    private readonly IClock _clock;

    public AuthService(
        IUtilisateurRepository utilisateurs,
        ITokenService tokenService,
        IRefreshTokenStore refreshTokens,
        IVerificateurMotDePasseCompromis compromis,
        ITotpService totp,
        IClock clock)
    {
        _utilisateurs = utilisateurs;
        _tokenService = tokenService;
        _refreshTokens = refreshTokens;
        _compromis = compromis;
        _totp = totp;
        _clock = clock;
    }

    public async Task<Resultat<ProfilDto>> InscrireAsync(
        InscriptionRequest dto,
        CancellationToken ct = default)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        if (await _utilisateurs.TrouverParEmailAsync(email, ct).ConfigureAwait(false) is not null)
        {
            return Resultat<ProfilDto>.Echec(ErreurMetier.EmailDejaUtilise);
        }

        if (await _compromis.EstCompromisAsync(dto.MotDePasse, ct).ConfigureAwait(false))
        {
            return Resultat<ProfilDto>.Echec(ErreursMetier.MotDePasseCompromis);
        }

        var utilisateur = new Utilisateur(
            Guid.NewGuid().ToString("N"),
            email,
            dto.Nom?.Trim() ?? string.Empty,
            dto.Prenom?.Trim() ?? string.Empty,
            _clock.UtcNow);

        await _utilisateurs.CreerAsync(utilisateur, dto.MotDePasse, ct).ConfigureAwait(false);
        await _utilisateurs
            .RemplacerRolesAsync(utilisateur.Id, [Roles.Membre], ct)
            .ConfigureAwait(false);

        return Resultat<ProfilDto>.Succes(MapperProfil(utilisateur, [Roles.Membre]));
    }

    public async Task<Resultat<TokenResponse>> ConnecterAsync(
        ConnexionRequest dto,
        CancellationToken ct = default)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        var utilisateur = await _utilisateurs.TrouverParEmailAsync(email, ct).ConfigureAwait(false);
        if (utilisateur is null
            || !utilisateur.Actif
            || utilisateur.EstVerrouille(_clock.UtcNow)
            || !await _utilisateurs
                .VerifierMotDePasseAsync(utilisateur, dto.MotDePasse, ct)
                .ConfigureAwait(false))
        {
            return Resultat<TokenResponse>.Echec(ErreurMetier.IdentifiantsInvalides);
        }

        if (await _utilisateurs
                .DeuxFacteursActifAsync(utilisateur.Id, ct)
                .ConfigureAwait(false))
        {
            var secret = await _utilisateurs
                .ObtenirSecretTotpAsync(utilisateur.Id, ct)
                .ConfigureAwait(false);
            var codeValide = !string.IsNullOrWhiteSpace(secret)
                && !string.IsNullOrWhiteSpace(dto.CodeTotp)
                && _totp.Verifier(secret, dto.CodeTotp, _clock.UtcNow);

            if (!codeValide)
            {
                return Resultat<TokenResponse>.Echec(
                    string.IsNullOrWhiteSpace(dto.CodeTotp)
                        ? ErreursMetier.CodeDeuxFacteursRequis
                        : ErreursMetier.CodeDeuxFacteursInvalide);
            }
        }

        var roles = await _utilisateurs.RolesAsync(utilisateur.Id, ct).ConfigureAwait(false);
        var (accessToken, accessExpiration) = _tokenService.GenererAccessToken(utilisateur, roles);
        var refreshToken = GenererJeton();
        var refreshExpiration = _clock.UtcNow.AddDays(7);

        await _refreshTokens.EnregistrerAsync(
            new RefreshToken(
                Guid.NewGuid(),
                utilisateur.Id,
                Empreinte(refreshToken),
                refreshExpiration,
                Guid.NewGuid()),
            ct).ConfigureAwait(false);

        return Resultat<TokenResponse>.Succes(
            new TokenResponse(accessToken, accessExpiration, refreshToken, refreshExpiration));
    }

    public async Task<Resultat<TokenResponse>> RafraichirAsync(
        string refreshToken,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return Resultat<TokenResponse>.Echec(ErreurMetier.JetonInvalide);
        }

        var empreinte = Empreinte(refreshToken);
        var jeton = await _refreshTokens
            .TrouverParEmpreinteAsync(empreinte, ct)
            .ConfigureAwait(false);

        if (jeton is null)
        {
            return Resultat<TokenResponse>.Echec(ErreurMetier.JetonInvalide);
        }

        if (!jeton.EstValide(_clock.UtcNow))
        {
            await _refreshTokens.RevoquerFamilleAsync(jeton.Famille, ct).ConfigureAwait(false);
            return Resultat<TokenResponse>.Echec(ErreurMetier.JetonInvalide);
        }

        var utilisateur = await _utilisateurs
            .TrouverParIdAsync(jeton.UtilisateurId, ct)
            .ConfigureAwait(false);
        if (utilisateur is null
            || !utilisateur.Actif
            || utilisateur.EstVerrouille(_clock.UtcNow))
        {
            await _refreshTokens.RevoquerFamilleAsync(jeton.Famille, ct).ConfigureAwait(false);
            return Resultat<TokenResponse>.Echec(ErreurMetier.JetonInvalide);
        }

        var roles = await _utilisateurs.RolesAsync(utilisateur.Id, ct).ConfigureAwait(false);
        var (accessToken, accessExpiration) = _tokenService.GenererAccessToken(utilisateur, roles);
        var nouveauRefresh = GenererJeton();
        var refreshExpiration = _clock.UtcNow.AddDays(7);
        var nouveauJeton = new RefreshToken(
            Guid.NewGuid(),
            utilisateur.Id,
            Empreinte(nouveauRefresh),
            refreshExpiration,
            jeton.Famille);

        try
        {
            await _refreshTokens.ConsommerAsync(jeton, nouveauJeton, ct).ConfigureAwait(false);
        }
        catch (ConcurrencyException)
        {
            await _refreshTokens.RevoquerFamilleAsync(jeton.Famille, ct).ConfigureAwait(false);
            return Resultat<TokenResponse>.Echec(ErreurMetier.JetonInvalide);
        }

        return Resultat<TokenResponse>.Succes(
            new TokenResponse(accessToken, accessExpiration, nouveauRefresh, refreshExpiration));
    }

    public async Task<Resultat<bool>> DeconnecterAsync(
        string utilisateurId,
        CancellationToken ct = default)
    {
        await _refreshTokens
            .RevoquerTousUtilisateurAsync(utilisateurId, ct)
            .ConfigureAwait(false);
        return Resultat<bool>.Succes(true);
    }

    public async Task<Resultat<ProfilDto>> ObtenirProfilAsync(
        string utilisateurId,
        CancellationToken ct = default)
    {
        var utilisateur = await _utilisateurs
            .TrouverParIdAsync(utilisateurId, ct)
            .ConfigureAwait(false);
        if (utilisateur is null)
        {
            return Resultat<ProfilDto>.Echec(ErreurMetier.UtilisateurIntrouvable);
        }

        var roles = await _utilisateurs.RolesAsync(utilisateur.Id, ct).ConfigureAwait(false);
        return Resultat<ProfilDto>.Succes(MapperProfil(utilisateur, roles));
    }

    public async Task<Resultat<ProfilDto>> ModifierProfilAsync(
        string utilisateurId,
        ProfilMajRequest dto,
        CancellationToken ct = default)
    {
        var utilisateur = await _utilisateurs
            .TrouverParIdAsync(utilisateurId, ct)
            .ConfigureAwait(false);
        if (utilisateur is null)
        {
            return Resultat<ProfilDto>.Echec(ErreurMetier.UtilisateurIntrouvable);
        }

        var email = dto.Email.Trim().ToLowerInvariant();
        if (!string.Equals(email, utilisateur.Email, StringComparison.OrdinalIgnoreCase)
            && await _utilisateurs.TrouverParEmailAsync(email, ct).ConfigureAwait(false) is not null)
        {
            return Resultat<ProfilDto>.Echec(ErreurMetier.EmailDejaUtilise);
        }

        utilisateur.ModifierProfil(
            email,
            dto.Nom?.Trim() ?? string.Empty,
            dto.Prenom?.Trim() ?? string.Empty);
        await _utilisateurs.MettreAJourProfilAsync(utilisateur, ct).ConfigureAwait(false);

        var roles = await _utilisateurs.RolesAsync(utilisateur.Id, ct).ConfigureAwait(false);
        return Resultat<ProfilDto>.Succes(MapperProfil(utilisateur, roles));
    }

    public async Task<Resultat<bool>> ChangerMotDePasseAsync(
        string utilisateurId,
        MotDePasseChangerRequest dto,
        CancellationToken ct = default)
    {
        var utilisateur = await _utilisateurs
            .TrouverParIdAsync(utilisateurId, ct)
            .ConfigureAwait(false);
        if (utilisateur is null)
        {
            return Resultat<bool>.Echec(ErreurMetier.UtilisateurIntrouvable);
        }

        if (!await _utilisateurs
                .VerifierMotDePasseAsync(utilisateur, dto.MotDePasseActuel, ct)
                .ConfigureAwait(false))
        {
            return Resultat<bool>.Echec(ErreursMetier.MotDePasseIncorrect);
        }

        if (string.Equals(dto.MotDePasseActuel, dto.NouveauMotDePasse, StringComparison.Ordinal))
        {
            return Resultat<bool>.Echec(ErreurMetier.OperationImpossible);
        }

        if (await _compromis.EstCompromisAsync(dto.NouveauMotDePasse, ct).ConfigureAwait(false))
        {
            return Resultat<bool>.Echec(ErreursMetier.MotDePasseCompromis);
        }

        await _utilisateurs
            .ChangerMotDePasseAsync(utilisateurId, dto.NouveauMotDePasse, ct)
            .ConfigureAwait(false);
        await _refreshTokens.RevoquerTousUtilisateurAsync(utilisateurId, ct).ConfigureAwait(false);
        return Resultat<bool>.Succes(true);
    }

    public async Task<Resultat<DeuxFacteursSetupDto>> InitierDeuxFacteursAsync(
        string utilisateurId,
        CancellationToken ct = default)
    {
        if (await _utilisateurs
                .DeuxFacteursActifAsync(utilisateurId, ct)
                .ConfigureAwait(false))
        {
            return Resultat<DeuxFacteursSetupDto>.Echec(ErreursMetier.DeuxFacteursDejaActif);
        }

        var utilisateur = await _utilisateurs
            .TrouverParIdAsync(utilisateurId, ct)
            .ConfigureAwait(false);
        if (utilisateur is null)
        {
            return Resultat<DeuxFacteursSetupDto>.Echec(ErreurMetier.UtilisateurIntrouvable);
        }

        var secret = _totp.GenererSecret();
        await _utilisateurs.DefinirSecretTotpAsync(utilisateurId, secret, ct).ConfigureAwait(false);
        return Resultat<DeuxFacteursSetupDto>.Succes(new DeuxFacteursSetupDto(
            secret,
            _totp.GenererUri(secret, utilisateur.Email, "MediaLib")));
    }

    public async Task<Resultat<bool>> ActiverDeuxFacteursAsync(
        string utilisateurId,
        DeuxFacteursActiverRequest dto,
        CancellationToken ct = default)
    {
        var secret = await _utilisateurs
            .ObtenirSecretTotpAsync(utilisateurId, ct)
            .ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(secret))
        {
            return Resultat<bool>.Echec(ErreursMetier.DeuxFacteursInactif);
        }

        if (!_totp.Verifier(secret, dto.Code, _clock.UtcNow))
        {
            return Resultat<bool>.Echec(ErreursMetier.CodeDeuxFacteursInvalide);
        }

        await _utilisateurs.ActiverDeuxFacteursAsync(utilisateurId, ct).ConfigureAwait(false);
        return Resultat<bool>.Succes(true);
    }

    public async Task<Resultat<bool>> DesactiverDeuxFacteursAsync(
        string utilisateurId,
        DeuxFacteursDesactiverRequest dto,
        CancellationToken ct = default)
    {
        if (!await _utilisateurs
                .DeuxFacteursActifAsync(utilisateurId, ct)
                .ConfigureAwait(false))
        {
            return Resultat<bool>.Echec(ErreursMetier.DeuxFacteursInactif);
        }

        var utilisateur = await _utilisateurs
            .TrouverParIdAsync(utilisateurId, ct)
            .ConfigureAwait(false);
        if (utilisateur is null)
        {
            return Resultat<bool>.Echec(ErreurMetier.UtilisateurIntrouvable);
        }

        if (!await _utilisateurs
                .VerifierMotDePasseAsync(utilisateur, dto.MotDePasse, ct)
                .ConfigureAwait(false))
        {
            return Resultat<bool>.Echec(ErreursMetier.MotDePasseIncorrect);
        }

        var secret = await _utilisateurs
            .ObtenirSecretTotpAsync(utilisateurId, ct)
            .ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(secret) || !_totp.Verifier(secret, dto.Code, _clock.UtcNow))
        {
            return Resultat<bool>.Echec(ErreursMetier.CodeDeuxFacteursInvalide);
        }

        await _utilisateurs.DesactiverDeuxFacteursAsync(utilisateurId, ct).ConfigureAwait(false);
        return Resultat<bool>.Succes(true);
    }

    public async Task<DeuxFacteursEtatDto> EtatDeuxFacteursAsync(
        string utilisateurId,
        CancellationToken ct = default)
    {
        var actif = await _utilisateurs
            .DeuxFacteursActifAsync(utilisateurId, ct)
            .ConfigureAwait(false);
        return new DeuxFacteursEtatDto(actif);
    }

    private static string GenererJeton()
    {
        var bytes = new byte[32];
        RandomNumberGenerator.Fill(bytes);
        return Convert.ToBase64String(bytes);
    }

    private static string Empreinte(string valeur) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(valeur)));

    private static ProfilDto MapperProfil(Utilisateur utilisateur, IEnumerable<string> roles)
    {
        var role = roles.Contains(Roles.Admin, StringComparer.Ordinal)
            ? Roles.Admin
            : roles.Contains(Roles.Bibliothecaire, StringComparer.Ordinal)
                ? Roles.Bibliothecaire
                : Roles.Membre;

        return new ProfilDto(
            utilisateur.Id,
            utilisateur.Email,
            utilisateur.Nom,
            utilisateur.Prenom,
            role,
            utilisateur.Actif);
    }
}
