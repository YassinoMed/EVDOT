namespace MediaLib.Application.Services.AuthExternes;

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using MediaLib.Application.Ports;
using MediaLib.Domain;
using MediaLib.Domain.Entities;
using MediaLib.Shared.Constants;
using MediaLib.Shared.Dto;

/// <summary>
/// Orchestration de l'authentification sociale (ADR 0020) : le fournisseur vérifie
/// l'identité, l'application rattache/crée le compte via les logins Identity, puis
/// émet ses propres jetons (JWT + rotation). Aucune fusion de comptes sur simple
/// égalité d'e-mail ; la liaison exige une session MediaLib authentifiée (capturée
/// au démarrage du flux, côté serveur).
/// </summary>
public sealed class AuthentificationExterneService(
    IFournisseursExternes fournisseurs,
    IUtilisateurRepository utilisateurs,
    ITokenService tokenService,
    IRefreshTokenStore refreshTokens,
    IUnitOfWork uow,
    IClock clock) : IAuthentificationExterneService
{
    private static readonly ErreurMetier EtatOauthInvalide =
        new("etat-oauth-invalide", "État invalide", "La demande d'authentification a expiré ou est invalide.", 400);

    private static readonly ErreurMetier FournisseurInconnu =
        new("fournisseur-inconnu", "Fournisseur inconnu", "Ce fournisseur d'authentification n'est pas pris en charge.", 400);

    private static readonly ErreurMetier EmailExterneNonVerifie = new(
        "email-non-verifie",
        "E-mail non vérifié",
        "Votre fournisseur n'a pas confirmé votre adresse e-mail : impossible de créer le compte.",
        400);

    private static readonly ErreurMetier CompteExistantLiaisonRequise = new(
        "compte-existant-lier-requis",
        "Compte déjà existant",
        "Un compte existe déjà avec cet e-mail : connectez-vous avec votre mot de passe, puis liez votre compte Google/GitHub depuis votre profil.",
        409);

    private static readonly ErreurMetier IdentiteExterneDupliquee = new(
        "identite-externe-dupliquee",
        "Identité déjà utilisée",
        "Ce compte externe est déjà rattaché à un autre profil MediaLib.",
        409);

    private static readonly ErreurMetier DerniereAuthentification = new(
        "derniere-authentification",
        "Dernière méthode d'authentification",
        "Vous ne pouvez pas détacher votre seule méthode de connexion sans mot de passe local.",
        409);

    private static readonly ErreurMetier CompteExterneIntrouvable = new(
        "compte-externe-introuvable",
        "Compte externe introuvable",
        "Ce fournisseur n'est pas rattaché à votre profil.",
        404);

    private static readonly string[] FournisseursPrisEnCharge = ["google", "github"];

    public async Task<Resultat<DemandeAutorisationExterne>> DemarrerConnexionAsync(
        string fournisseur,
        string urlRetour,
        CancellationToken ct = default)
    {
        if (!UrlRetourLocale(urlRetour))
        {
            return Resultat<DemandeAutorisationExterne>.Echec(ErreurMetier.ParametreInvalide);
        }

        if (!fournisseurs.EstConfigure(Fournisseur(fournisseur)))
        {
            return Resultat<DemandeAutorisationExterne>.Echec(FournisseurInconnu);
        }

        return await fournisseurs.DemarrerAsync(Fournisseur(fournisseur), Normaliser(urlRetour), ct).ConfigureAwait(false);
    }

    public async Task<Resultat<DemandeAutorisationExterne>> DemarrerLiaisonAsync(
        string utilisateurId,
        string fournisseur,
        string urlRetour,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(utilisateurId))
        {
            return Resultat<DemandeAutorisationExterne>.Echec(ErreursMetier.UtilisateurRequis);
        }

        if (!UrlRetourLocale(urlRetour))
        {
            return Resultat<DemandeAutorisationExterne>.Echec(ErreurMetier.ParametreInvalide);
        }

        if (!fournisseurs.EstConfigure(Fournisseur(fournisseur)))
        {
            return Resultat<DemandeAutorisationExterne>.Echec(FournisseurInconnu);
        }

        return await fournisseurs
            .DemarrerLiaisonAsync(Fournisseur(fournisseur), utilisateurId, Normaliser(urlRetour), ct)
            .ConfigureAwait(false);
    }

    public async Task<Resultat<ResultatConnexionExterne>> TerminerAsync(
        string code,
        string etat,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(etat))
        {
            return Resultat<ResultatConnexionExterne>.Echec(EtatOauthInvalide);
        }

        var rappel = await fournisseurs.TerminerAsync(code, etat, ct).ConfigureAwait(false);
        if (!rappel.EstSucces)
        {
            return Resultat<ResultatConnexionExterne>.Echec(rappel.Erreur!);
        }

        var valeur = rappel.Valeur!;
        if (valeur.Mode == "liaison")
        {
            return await LierAsync(valeur, ct).ConfigureAwait(false);
        }

        return await ConnecterOuInscrireAsync(valeur, ct).ConfigureAwait(false);
    }

    public async Task<Resultat<ComptesExternesDto>> ComptesAsync(
        string utilisateurId,
        CancellationToken ct = default)
    {
        var logins = await utilisateurs.LoginsAsync(utilisateurId, ct).ConfigureAwait(false);
        var motDePasse = await utilisateurs.AUnMotDePasseAsync(utilisateurId, ct).ConfigureAwait(false);
        return Resultat<ComptesExternesDto>.Succes(
            new ComptesExternesDto(
                motDePasse,
                logins.Select(login => new CompteExterneDto(login.Fournisseur, login.NomAffiche ?? login.Fournisseur))
                    .ToList()));
    }

    public async Task<Resultat<bool>> DeLierAsync(
        string utilisateurId,
        string fournisseur,
        CancellationToken ct = default)
    {
        var logins = await utilisateurs.LoginsAsync(utilisateurId, ct).ConfigureAwait(false);
        var login = logins.FirstOrDefault(item =>
            string.Equals(item.Fournisseur, fournisseur, StringComparison.OrdinalIgnoreCase));
        if (login.Fournisseur is null)
        {
            return Resultat<bool>.Echec(CompteExterneIntrouvable);
        }

        var motDePasseActif = await utilisateurs.AUnMotDePasseAsync(utilisateurId, ct).ConfigureAwait(false);
        if (!motDePasseActif && logins.Count == 1)
        {
            // Dernière méthode d'authentification utilisable : refus (ADR 0020 §4).
            return Resultat<bool>.Echec(DerniereAuthentification);
        }

        await utilisateurs.RetirerLoginAsync(login.Fournisseur, login.CleFournisseur, ct).ConfigureAwait(false);
        await TracerAsync(utilisateurId, "deliaison-externe", login.Fournisseur, null, ct).ConfigureAwait(false);
        return Resultat<bool>.Succes(true);
    }

    // ---- Rappel : connexion / inscription ----

    private async Task<Resultat<ResultatConnexionExterne>> ConnecterOuInscrireAsync(
        RappelExterne rappel,
        CancellationToken ct)
    {
        var valeur = rappel.Identite;
        var (utilisateurExistant, _) = await utilisateurs
            .TrouverParLoginAsync(valeur.Fournisseur, valeur.CleFournisseur, ct)
            .ConfigureAwait(false);

        Utilisateur utilisateur;
        var mode = "connexion";
        if (utilisateurExistant is not null)
        {
            utilisateur = (await utilisateurs.TrouverParIdAsync(utilisateurExistant, ct).ConfigureAwait(false))!;
            if (!utilisateur.Actif || utilisateur.EstVerrouille(clock.UtcNow))
            {
                // Message générique : ne jamais révéler l'état réel du compte.
                return Resultat<ResultatConnexionExterne>.Echec(ErreurMetier.IdentifiantsInvalides);
            }

            await TracerAsync(
                utilisateur.Id,
                "connexion-externe",
                valeur.Fournisseur,
                $"cle={Tronquer(valeur.CleFournisseur)}",
                ct).ConfigureAwait(false);
        }
        else
        {
            // Jamais de fusion automatique sur égalité d'e-mail (ADR 0020 §4).
            var compteMemeEmail = await utilisateurs.TrouverParEmailAsync(valeur.Email, ct).ConfigureAwait(false);
            if (compteMemeEmail is not null)
            {
                return Resultat<ResultatConnexionExterne>.Echec(CompteExistantLiaisonRequise);
            }

            if (!valeur.EmailVerifie)
            {
                return Resultat<ResultatConnexionExterne>.Echec(EmailExterneNonVerifie);
            }

            utilisateur = new Utilisateur(
                Guid.NewGuid().ToString("N"),
                valeur.Email,
                valeur.Nom ?? string.Empty,
                valeur.Prenom ?? string.Empty,
                clock.UtcNow);
            await utilisateurs.CreerSansMotDePasseAsync(utilisateur, ct).ConfigureAwait(false);
            await utilisateurs.RemplacerRolesAsync(utilisateur.Id, [Roles.Membre], ct).ConfigureAwait(false);
            await utilisateurs
                .AjouterLoginAsync(utilisateur.Id, valeur.Fournisseur, valeur.CleFournisseur, ct)
                .ConfigureAwait(false);
            mode = "inscription";
            await TracerAsync(
                utilisateur.Id,
                "inscription-externe",
                valeur.Fournisseur,
                $"cle={Tronquer(valeur.CleFournisseur)}",
                ct).ConfigureAwait(false);
        }

        var jetons = await EmettreJetonsAsync(utilisateur, ct).ConfigureAwait(false);
        return Resultat<ResultatConnexionExterne>.Succes(
            new ResultatConnexionExterne(mode, jetons, rappel.UrlRetour));
    }

    // ---- Rappel : liaison (utilisateur capturé côté serveur au démarrage) ----

    private async Task<Resultat<ResultatConnexionExterne>> LierAsync(RappelExterne rappel, CancellationToken ct)
    {
        var valeur = rappel.Identite;
        if (string.IsNullOrWhiteSpace(rappel.UtilisateurIdLiaison))
        {
            return Resultat<ResultatConnexionExterne>.Echec(EtatOauthInvalide);
        }

        var (proprietaire, _) = await utilisateurs
            .TrouverParLoginAsync(valeur.Fournisseur, valeur.CleFournisseur, ct)
            .ConfigureAwait(false);
        if (proprietaire is not null)
        {
            return Resultat<ResultatConnexionExterne>.Echec(IdentiteExterneDupliquee);
        }

        await utilisateurs
            .AjouterLoginAsync(rappel.UtilisateurIdLiaison, valeur.Fournisseur, valeur.CleFournisseur, ct)
            .ConfigureAwait(false);
        await TracerAsync(
            rappel.UtilisateurIdLiaison,
            "liaison-externe",
            valeur.Fournisseur,
            $"cle={Tronquer(valeur.CleFournisseur)}",
            ct).ConfigureAwait(false);
        return Resultat<ResultatConnexionExterne>.Succes(
            new ResultatConnexionExterne("liaison", null, rappel.UrlRetour));
    }

    // ---- Jetons (même pattern que AuthService) ----

    private async Task<TokenResponse> EmettreJetonsAsync(Utilisateur utilisateur, CancellationToken ct)
    {
        var roles = await utilisateurs.RolesAsync(utilisateur.Id, ct).ConfigureAwait(false);
        var (accessToken, accessExpiration) = tokenService.GenererAccessToken(utilisateur, roles);
        var refreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
        var refreshExpiration = clock.UtcNow.AddDays(7);
        await refreshTokens.EnregistrerAsync(
            new RefreshToken(
                Guid.NewGuid(),
                utilisateur.Id,
                Empreinte(refreshToken),
                refreshExpiration,
                Guid.NewGuid()),
            ct).ConfigureAwait(false);
        return new TokenResponse(accessToken, accessExpiration, refreshToken, refreshExpiration);
    }

    // ---- Aides ----

    private static string Fournisseur(string fournisseur) => fournisseur.Trim().ToLowerInvariant();

    private static bool UrlRetourLocale(string urlRetour) =>
        urlRetour.StartsWith('/')
        && !urlRetour.StartsWith("//", StringComparison.Ordinal);

    private static string Normaliser(string urlRetour) => urlRetour;

    private static string Empreinte(string valeur) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(valeur)));

    private static string Tronquer(string valeur) =>
        valeur.Length <= 8 ? valeur : valeur[..8] + "…";

    private async Task TracerAsync(
        string? utilisateurId,
        string action,
        string fournisseur,
        string? details,
        CancellationToken ct)
    {
        await uow.JournalAudit.AjouterAsync(
            new JournalAudit(
                0,
                utilisateurId,
                action,
                "Compte",
                fournisseur,
                details,
                clock.UtcNow,
                null),
            ct).ConfigureAwait(false);
        await uow.EnregistrerAsync(ct).ConfigureAwait(false);
    }
}
