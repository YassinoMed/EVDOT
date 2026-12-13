namespace MediaLib.Application.Services;

using MediaLib.Application.Ports;
using MediaLib.Domain;
using MediaLib.Shared.Constants;
using MediaLib.Shared.Dto;

public sealed class AdminService : IAdminService
{
    private readonly IUtilisateurRepository _utilisateurs;
    private readonly IRefreshTokenStore _refreshTokens;

    public AdminService(IUtilisateurRepository utilisateurs, IRefreshTokenStore refreshTokens)
    {
        _utilisateurs = utilisateurs;
        _refreshTokens = refreshTokens;
    }

    public async Task<List<UtilisateurAdminDto>> ListerUtilisateursAsync(CancellationToken ct = default)
    {
        var utilisateurs = await _utilisateurs.ListerAsync(ct).ConfigureAwait(false);
        var resultat = new List<UtilisateurAdminDto>(utilisateurs.Count);

        foreach (var utilisateur in utilisateurs.OrderBy(item => item.Email, StringComparer.OrdinalIgnoreCase))
        {
            var roles = await _utilisateurs.RolesAsync(utilisateur.Id, ct).ConfigureAwait(false);
            resultat.Add(new UtilisateurAdminDto(
                utilisateur.Id,
                utilisateur.Email,
                utilisateur.Nom,
                utilisateur.Prenom,
                utilisateur.NomComplet,
                roles,
                utilisateur.Actif,
                utilisateur.DateInscription,
                utilisateur.LockoutEnd));
        }

        return resultat;
    }

    public async Task<Resultat<bool>> ChangerRoleAsync(
        string utilisateurId,
        string role,
        CancellationToken ct = default)
    {
        if (!Roles.Tous.Contains(role, StringComparer.Ordinal))
        {
            return Resultat<bool>.Echec(ErreurMetier.RoleInvalide);
        }

        if (await _utilisateurs.TrouverParIdAsync(utilisateurId, ct).ConfigureAwait(false) is null)
        {
            return Resultat<bool>.Echec(ErreurMetier.UtilisateurIntrouvable);
        }

        await _utilisateurs.RemplacerRolesAsync(utilisateurId, [role], ct).ConfigureAwait(false);
        return Resultat<bool>.Succes(true);
    }

    public async Task<Resultat<bool>> DesactiverAsync(
        string utilisateurId,
        CancellationToken ct = default)
    {
        if (await _utilisateurs.TrouverParIdAsync(utilisateurId, ct).ConfigureAwait(false) is null)
        {
            return Resultat<bool>.Echec(ErreurMetier.UtilisateurIntrouvable);
        }

        await _utilisateurs.DefinirActivationAsync(utilisateurId, false, ct).ConfigureAwait(false);
        await _refreshTokens.RevoquerTousUtilisateurAsync(utilisateurId, ct).ConfigureAwait(false);
        return Resultat<bool>.Succes(true);
    }

    public async Task<Resultat<bool>> ReactiverAsync(
        string utilisateurId,
        CancellationToken ct = default)
    {
        if (await _utilisateurs.TrouverParIdAsync(utilisateurId, ct).ConfigureAwait(false) is null)
        {
            return Resultat<bool>.Echec(ErreurMetier.UtilisateurIntrouvable);
        }

        await _utilisateurs.DefinirActivationAsync(utilisateurId, true, ct).ConfigureAwait(false);
        return Resultat<bool>.Succes(true);
    }

    public async Task<Resultat<bool>> SupprimerAsync(
        string utilisateurId,
        string utilisateurIdCourant,
        CancellationToken ct = default)
    {
        if (string.Equals(utilisateurId, utilisateurIdCourant, StringComparison.Ordinal))
        {
            return Resultat<bool>.Echec(ErreurMetier.AutoSuppressionInterdite);
        }

        if (await _utilisateurs.TrouverParIdAsync(utilisateurId, ct).ConfigureAwait(false) is null)
        {
            return Resultat<bool>.Echec(ErreurMetier.UtilisateurIntrouvable);
        }

        await _refreshTokens.RevoquerTousUtilisateurAsync(utilisateurId, ct).ConfigureAwait(false);
        await _utilisateurs.SupprimerAsync(utilisateurId, ct).ConfigureAwait(false);
        return Resultat<bool>.Succes(true);
    }
}
