namespace MediaLib.Infrastructure.Services;

using MediaLib.Application.Ports;
using MediaLib.Domain.Entities;
using MediaLib.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

public sealed class EfUtilisateurRepository : IUtilisateurRepository
{
    private readonly UserManager<AppUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly SignInManager<AppUser> _signInManager;

    public EfUtilisateurRepository(
        UserManager<AppUser> userManager,
        RoleManager<IdentityRole> roleManager,
        SignInManager<AppUser> signInManager)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _signInManager = signInManager;
    }

    public async Task<Utilisateur?> TrouverParEmailAsync(
        string email,
        CancellationToken ct = default)
    {
        var utilisateur = await _userManager.FindByEmailAsync(email.Trim()).ConfigureAwait(false);
        return utilisateur is null ? null : Mapper(utilisateur);
    }

    public async Task<Utilisateur?> TrouverParIdAsync(
        string id,
        CancellationToken ct = default)
    {
        var utilisateur = await _userManager.FindByIdAsync(id).ConfigureAwait(false);
        return utilisateur is null ? null : Mapper(utilisateur);
    }

    public async Task<IReadOnlyList<Utilisateur>> ListerAsync(CancellationToken ct = default)
    {
        var utilisateurs = await _userManager.Users
            .AsNoTracking()
            .ToListAsync(ct)
            .ConfigureAwait(false);
        return utilisateurs.Select(Mapper).ToList();
    }

    public async Task<IReadOnlyList<string>> RolesAsync(
        string utilisateurId,
        CancellationToken ct = default)
    {
        var utilisateur = await _userManager.FindByIdAsync(utilisateurId).ConfigureAwait(false);
        return utilisateur is null
            ? []
            : (await _userManager.GetRolesAsync(utilisateur).ConfigureAwait(false)).ToList();
    }

    public async Task<bool> VerifierMotDePasseAsync(
        Utilisateur utilisateur,
        string motDePasse,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(utilisateur);
        var appUser = await _userManager.FindByIdAsync(utilisateur.Id).ConfigureAwait(false);
        if (appUser is null)
        {
            return false;
        }

        var resultat = await _signInManager
            .CheckPasswordSignInAsync(appUser, motDePasse, lockoutOnFailure: true)
            .ConfigureAwait(false);
        return resultat.Succeeded;
    }

    public async Task CreerAsync(
        Utilisateur utilisateur,
        string motDePasse,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(utilisateur);
        var appUser = new AppUser
        {
            Id = utilisateur.Id,
            UserName = utilisateur.Email,
            Email = utilisateur.Email,
            Nom = utilisateur.Nom,
            Prenom = utilisateur.Prenom,
            DateInscription = utilisateur.DateInscription,
            Actif = utilisateur.Actif,
            EmailConfirmed = true,
            LockoutEnabled = true,
        };

        var resultat = await _userManager.CreateAsync(appUser, motDePasse).ConfigureAwait(false);
        if (!resultat.Succeeded)
        {
            throw new InvalidOperationException(
                string.Join("; ", resultat.Errors.Select(erreur => erreur.Description)));
        }
    }

    public async Task RemplacerRolesAsync(
        string utilisateurId,
        IReadOnlyCollection<string> roles,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(roles);
        var utilisateur = await _userManager.FindByIdAsync(utilisateurId).ConfigureAwait(false);
        if (utilisateur is null)
        {
            throw new InvalidOperationException("L'utilisateur à modifier est introuvable.");
        }

        var rolesActuels = await _userManager.GetRolesAsync(utilisateur).ConfigureAwait(false);
        if (rolesActuels.Count > 0)
        {
            var resultatRetrait = await _userManager
                .RemoveFromRolesAsync(utilisateur, rolesActuels)
                .ConfigureAwait(false);
            if (!resultatRetrait.Succeeded)
            {
                throw new InvalidOperationException(
                    string.Join("; ", resultatRetrait.Errors.Select(erreur => erreur.Description)));
            }
        }

        foreach (var role in roles.Distinct(StringComparer.Ordinal))
        {
            if (!await _roleManager.RoleExistsAsync(role).ConfigureAwait(false))
            {
                var resultatCreation = await _roleManager
                    .CreateAsync(new IdentityRole(role))
                    .ConfigureAwait(false);
                if (!resultatCreation.Succeeded)
                {
                    throw new InvalidOperationException(
                        string.Join("; ", resultatCreation.Errors.Select(erreur => erreur.Description)));
                }
            }
        }

        if (roles.Count > 0)
        {
            var resultatAjout = await _userManager
                .AddToRolesAsync(utilisateur, roles)
                .ConfigureAwait(false);
            if (!resultatAjout.Succeeded)
            {
                throw new InvalidOperationException(
                    string.Join("; ", resultatAjout.Errors.Select(erreur => erreur.Description)));
            }
        }
    }

    public async Task DefinirActivationAsync(
        string utilisateurId,
        bool actif,
        CancellationToken ct = default)
    {
        var utilisateur = await _userManager.FindByIdAsync(utilisateurId).ConfigureAwait(false);
        if (utilisateur is null)
        {
            throw new InvalidOperationException("L'utilisateur à modifier est introuvable.");
        }

        utilisateur.Actif = actif;
        var resultat = await _userManager.UpdateAsync(utilisateur).ConfigureAwait(false);
        if (!resultat.Succeeded)
        {
            throw new InvalidOperationException(
                string.Join("; ", resultat.Errors.Select(erreur => erreur.Description)));
        }
    }

    public async Task MettreAJourProfilAsync(
        Utilisateur utilisateur,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(utilisateur);
        var appUser = await _userManager.FindByIdAsync(utilisateur.Id).ConfigureAwait(false)
            ?? throw new InvalidOperationException("L'utilisateur à modifier est introuvable.");

        appUser.Nom = utilisateur.Nom;
        appUser.Prenom = utilisateur.Prenom;

        // L'e-mail sert aussi de UserName (identifiant de connexion) : les deux sont
        // maintenus ensemble pour que FindByEmailAsync / la connexion continuent de fonctionner.
        if (!string.Equals(appUser.Email, utilisateur.Email, StringComparison.OrdinalIgnoreCase))
        {
            var resultatEmail = await _userManager
                .SetEmailAsync(appUser, utilisateur.Email)
                .ConfigureAwait(false);
            if (!resultatEmail.Succeeded)
            {
                throw new InvalidOperationException(
                    string.Join("; ", resultatEmail.Errors.Select(erreur => erreur.Description)));
            }

            var resultatUserName = await _userManager
                .SetUserNameAsync(appUser, utilisateur.Email)
                .ConfigureAwait(false);
            if (!resultatUserName.Succeeded)
            {
                throw new InvalidOperationException(
                    string.Join("; ", resultatUserName.Errors.Select(erreur => erreur.Description)));
            }
        }

        var resultat = await _userManager.UpdateAsync(appUser).ConfigureAwait(false);
        if (!resultat.Succeeded)
        {
            throw new InvalidOperationException(
                string.Join("; ", resultat.Errors.Select(erreur => erreur.Description)));
        }
    }

    public async Task ChangerMotDePasseAsync(
        string utilisateurId,
        string nouveauMotDePasse,
        CancellationToken ct = default)
    {
        var utilisateur = await _userManager.FindByIdAsync(utilisateurId).ConfigureAwait(false);
        if (utilisateur is null)
        {
            throw new InvalidOperationException("L'utilisateur à modifier est introuvable.");
        }

        var token = await _userManager.GeneratePasswordResetTokenAsync(utilisateur).ConfigureAwait(false);
        var resultat = await _userManager.ResetPasswordAsync(utilisateur, token, nouveauMotDePasse)
            .ConfigureAwait(false);
        if (!resultat.Succeeded)
        {
            throw new InvalidOperationException(
                string.Join("; ", resultat.Errors.Select(erreur => erreur.Description)));
        }
    }

    public async Task<int> CompterAsync(CancellationToken ct = default) =>
        await _userManager.Users.CountAsync(ct).ConfigureAwait(false);

    public async Task<bool> DeuxFacteursActifAsync(
        string utilisateurId,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var utilisateur = await _userManager.FindByIdAsync(utilisateurId).ConfigureAwait(false);
        return utilisateur is not null && utilisateur.TwoFactorEnabled;
    }

    public async Task<string?> ObtenirSecretTotpAsync(
        string utilisateurId,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var utilisateur = await _userManager.FindByIdAsync(utilisateurId).ConfigureAwait(false);
        return utilisateur?.TotpSecret;
    }

    public async Task DefinirSecretTotpAsync(
        string utilisateurId,
        string secret,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var utilisateur = await _userManager.FindByIdAsync(utilisateurId).ConfigureAwait(false)
            ?? throw new InvalidOperationException("L'utilisateur à modifier est introuvable.");
        utilisateur.TotpSecret = secret;
        var resultat = await _userManager.UpdateAsync(utilisateur).ConfigureAwait(false);
        if (!resultat.Succeeded)
        {
            throw new InvalidOperationException(
                string.Join("; ", resultat.Errors.Select(erreur => erreur.Description)));
        }
    }

    public async Task ActiverDeuxFacteursAsync(
        string utilisateurId,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var utilisateur = await _userManager.FindByIdAsync(utilisateurId).ConfigureAwait(false)
            ?? throw new InvalidOperationException("L'utilisateur à modifier est introuvable.");
        utilisateur.TwoFactorEnabled = true;
        var resultat = await _userManager.UpdateAsync(utilisateur).ConfigureAwait(false);
        if (!resultat.Succeeded)
        {
            throw new InvalidOperationException(
                string.Join("; ", resultat.Errors.Select(erreur => erreur.Description)));
        }
    }

    public async Task DesactiverDeuxFacteursAsync(
        string utilisateurId,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var utilisateur = await _userManager.FindByIdAsync(utilisateurId).ConfigureAwait(false)
            ?? throw new InvalidOperationException("L'utilisateur à modifier est introuvable.");
        utilisateur.TwoFactorEnabled = false;
        utilisateur.TotpSecret = null;
        var resultat = await _userManager.UpdateAsync(utilisateur).ConfigureAwait(false);
        if (!resultat.Succeeded)
        {
            throw new InvalidOperationException(
                string.Join("; ", resultat.Errors.Select(erreur => erreur.Description)));
        }
    }

    // ---- Logins externes (Phase 4.5) : table AspNetUserLogins standard d'Identity ----

    public async Task CreerSansMotDePasseAsync(Utilisateur utilisateur, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(utilisateur);
        var appUser = new AppUser
        {
            Id = utilisateur.Id,
            UserName = utilisateur.Email,
            Email = utilisateur.Email,
            Nom = utilisateur.Nom,
            Prenom = utilisateur.Prenom,
            DateInscription = utilisateur.DateInscription,
            Actif = utilisateur.Actif,
            // E-mail vérifié par le fournisseur (Google id_token / GitHub primary+verified).
            EmailConfirmed = true,
            LockoutEnabled = true,
        };

        var resultat = await _userManager.CreateAsync(appUser).ConfigureAwait(false);
        if (!resultat.Succeeded)
        {
            throw new InvalidOperationException(
                string.Join("; ", resultat.Errors.Select(erreur => erreur.Description)));
        }
    }

    public async Task AjouterLoginAsync(
        string utilisateurId,
        string fournisseur,
        string cleFournisseur,
        CancellationToken ct = default)
    {
        var utilisateur = await TrouverAppUserAsync(utilisateurId).ConfigureAwait(false);
        var login = new UserLoginInfo(fournisseur, cleFournisseur, fournisseur);
        var resultat = await _userManager.AddLoginAsync(utilisateur, login).ConfigureAwait(false);
        if (!resultat.Succeeded)
        {
            throw new InvalidOperationException(
                string.Join("; ", resultat.Errors.Select(erreur => erreur.Description)));
        }
    }

    public async Task RetirerLoginAsync(
        string fournisseur,
        string cleFournisseur,
        CancellationToken ct = default)
    {
        var proprietaire = await _userManager.FindByLoginAsync(fournisseur, cleFournisseur).ConfigureAwait(false);
        if (proprietaire is null)
        {
            return;
        }

        var resultat = await _userManager
            .RemoveLoginAsync(proprietaire, fournisseur, cleFournisseur)
            .ConfigureAwait(false);
        if (!resultat.Succeeded)
        {
            throw new InvalidOperationException(
                string.Join("; ", resultat.Errors.Select(erreur => erreur.Description)));
        }
    }

    public async Task<IReadOnlyList<(string Fournisseur, string CleFournisseur, string? NomAffiche)>> LoginsAsync(
        string utilisateurId,
        CancellationToken ct = default)
    {
        var utilisateur = await TrouverAppUserAsync(utilisateurId).ConfigureAwait(false);
        var logins = await _userManager.GetLoginsAsync(utilisateur).ConfigureAwait(false);
        return logins
            .Select(login => (login.LoginProvider, login.ProviderKey, (string?)login.ProviderDisplayName))
            .ToList();
    }

    public async Task<(string? UtilisateurId, string? NomAffiche)> TrouverParLoginAsync(
        string fournisseur,
        string cleFournisseur,
        CancellationToken ct = default)
    {
        var utilisateur = await _userManager.FindByLoginAsync(fournisseur, cleFournisseur).ConfigureAwait(false);
        return utilisateur is null ? (null, null) : (utilisateur.Id, null);
    }

    public async Task<bool> AUnMotDePasseAsync(string utilisateurId, CancellationToken ct = default)
    {
        var utilisateur = await TrouverAppUserAsync(utilisateurId).ConfigureAwait(false);
        return await _userManager.HasPasswordAsync(utilisateur).ConfigureAwait(false);
    }

    public async Task SupprimerAsync(string utilisateurId, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var utilisateur = await TrouverAppUserAsync(utilisateurId).ConfigureAwait(false);
        var resultat = await _userManager.DeleteAsync(utilisateur).ConfigureAwait(false);
        if (!resultat.Succeeded)
        {
            throw new InvalidOperationException(
                string.Join("; ", resultat.Errors.Select(erreur => erreur.Description)));
        }
    }

    private async Task<AppUser> TrouverAppUserAsync(string utilisateurId)
    {
        var utilisateur = await _userManager.FindByIdAsync(utilisateurId).ConfigureAwait(false)
            ?? throw new InvalidOperationException("L'utilisateur à modifier est introuvable.");
        return utilisateur;
    }

    private static Utilisateur Mapper(AppUser utilisateur) => new(
        utilisateur.Id,
        utilisateur.Email ?? string.Empty,
        utilisateur.Nom,
        utilisateur.Prenom,
        utilisateur.DateInscription,
        utilisateur.Actif,
        utilisateur.LockoutEnd);
}
