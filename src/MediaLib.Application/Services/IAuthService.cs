namespace MediaLib.Application.Services;

using MediaLib.Domain;
using MediaLib.Shared.Dto;

public interface IAuthService
{
    Task<Resultat<ProfilDto>> InscrireAsync(InscriptionRequest dto, CancellationToken ct = default);
    Task<Resultat<TokenResponse>> ConnecterAsync(ConnexionRequest dto, CancellationToken ct = default);
    Task<Resultat<TokenResponse>> RafraichirAsync(string refreshToken, CancellationToken ct = default);
    Task<Resultat<bool>> DeconnecterAsync(string utilisateurId, CancellationToken ct = default);
    Task<Resultat<ProfilDto>> ObtenirProfilAsync(string utilisateurId, CancellationToken ct = default);
    Task<Resultat<ProfilDto>> ModifierProfilAsync(
        string utilisateurId,
        ProfilMajRequest dto,
        CancellationToken ct = default);
    Task<Resultat<bool>> ChangerMotDePasseAsync(
        string utilisateurId,
        MotDePasseChangerRequest dto,
        CancellationToken ct = default);
    Task<Resultat<DeuxFacteursSetupDto>> InitierDeuxFacteursAsync(
        string utilisateurId,
        CancellationToken ct = default);
    Task<Resultat<bool>> ActiverDeuxFacteursAsync(
        string utilisateurId,
        DeuxFacteursActiverRequest dto,
        CancellationToken ct = default);
    Task<Resultat<bool>> DesactiverDeuxFacteursAsync(
        string utilisateurId,
        DeuxFacteursDesactiverRequest dto,
        CancellationToken ct = default);
    Task<DeuxFacteursEtatDto> EtatDeuxFacteursAsync(string utilisateurId, CancellationToken ct = default);
}
