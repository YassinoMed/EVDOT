namespace MediaLib.Web.Tests;

using Bunit;
using MediaLib.Shared.Dto;
using MediaLib.Web.Client.Api;
using MediaLib.Web.Client.Pages.Profil;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

/// <summary>
/// E5 — page /profil : le formulaire est pré-rempli avec le profil courant et
/// la soumission appelle PUT /api/compte/profil via ICompteApi.
/// </summary>
public sealed class ProfilPageTests
{
    [Fact]
    public void LaPagePreRemplitLeFormulaireAvecLeProfilCourant()
    {
        var profil = new ProfilDto("u1", "camille@example.test", "Dupont", "Camille", "Membre", true);
        using var contexte = CreerContexte(profil, out _);

        var composant = contexte.Render<Informations>();

        composant.Markup.ShouldContain("camille@example.test");
        composant.Markup.ShouldContain("Dupont");
        composant.Markup.ShouldContain("Camille");
    }

    [Fact]
    public void SoumettreLeFormulaireEnvoieLaRequeteEtAfficheLeSucces()
    {
        var profil = new ProfilDto("u1", "camille@example.test", "Dupont", "Camille", "Membre", true);
        using var contexte = CreerContexte(profil, out var compteApi);

        var composant = contexte.Render<Informations>();
        composant.Find("form").Submit();

        compteApi.DerniereDemande.ShouldNotBeNull();
        compteApi.DerniereDemande.Email.ShouldBe("camille@example.test");
        compteApi.DerniereDemande.Nom.ShouldBe("Dupont");
        compteApi.DerniereDemande.Prenom.ShouldBe("Camille");
        composant.Markup.ShouldContain("Vos informations ont été mises à jour.");
    }

    private static BunitContext CreerContexte(ProfilDto profil, out FakeCompteApi compteApi)
    {
        var contexte = new BunitContext();
        contexte.JSInterop.Mode = JSRuntimeMode.Loose;
        compteApi = new FakeCompteApi();
        contexte.Services.AddSingleton<IAuthApi>(new FakeAuthApi(profil));
        contexte.Services.AddSingleton<ICompteApi>(compteApi);
        return contexte;
    }

    private sealed class FakeAuthApi(ProfilDto profil) : IAuthApi
    {
        public Task<ProfilDto?> ObtenirProfilAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<ProfilDto?>(profil);
    }

    private sealed class FakeCompteApi : ICompteApi
    {
        public ProfilMajRequest? DerniereDemande { get; private set; }

        public Task<ProfilDto> ModifierProfilAsync(
            ProfilMajRequest demande,
            CancellationToken cancellationToken = default)
        {
            DerniereDemande = demande;
            return Task.FromResult(new ProfilDto(
                "u1",
                demande.Email,
                demande.Nom ?? string.Empty,
                demande.Prenom ?? string.Empty,
                "Membre",
                true));
        }

        public Task<DeuxFacteursEtatDto> EtatDeuxFacteursAsync(CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<DeuxFacteursSetupDto> InitierDeuxFacteursAsync(CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task ActiverDeuxFacteursAsync(string code, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task DesactiverDeuxFacteursAsync(string motDePasse, string code, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task ChangerMotDePasseAsync(string motDePasseActuel, string nouveauMotDePasse, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
