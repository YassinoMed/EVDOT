namespace MediaLib.Application.Tests;

using MediaLib.Application.Services;
using MediaLib.Application.Tests.Fakes;
using MediaLib.Domain.Entities;
using MediaLib.Shared.Constants;
using MediaLib.Shared.Dto;
using Shouldly;
using Xunit;

public sealed class UtilisateursCrudTests
{
    [Fact]
    public async Task UtilisateurListerAsyncExposeRolesEtEtat()
    {
        var contexte = CreerContexte();
        contexte.Utilisateurs.Ajouter(DonneesEssai.Utilisateur());
        contexte.Utilisateurs.DefinirRoles("membre-1", Roles.Membre);

        var utilisateurs = await contexte.Service.ListerUtilisateursAsync();

        utilisateurs.Count.ShouldBe(1);
        utilisateurs[0].Email.ShouldBe("membre-1@exemple.test");
        utilisateurs[0].Roles.ShouldBe([Roles.Membre]);
        utilisateurs[0].Actif.ShouldBeTrue();
    }

    [Fact]
    public async Task UtilisateurChangerRoleAsyncSucces()
    {
        var contexte = CreerContexte();
        contexte.Utilisateurs.Ajouter(DonneesEssai.Utilisateur());
        contexte.Utilisateurs.DefinirRoles("membre-1", Roles.Membre);

        var resultat = await contexte.Service.ChangerRoleAsync("membre-1", Roles.Bibliothecaire);

        resultat.EstSucces.ShouldBeTrue();
        var roles = await contexte.Utilisateurs.RolesAsync("membre-1");
        roles.ShouldBe([Roles.Bibliothecaire]);
    }

    [Fact]
    public async Task UtilisateurChangerRoleAsyncInvalideRefuse()
    {
        var contexte = CreerContexte();
        contexte.Utilisateurs.Ajouter(DonneesEssai.Utilisateur());

        var resultat = await contexte.Service.ChangerRoleAsync("membre-1", "SuperAdmin");

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("role-invalide");
    }

    [Fact]
    public async Task UtilisateurChangerRoleAsyncIntrouvableRefuse()
    {
        var contexte = CreerContexte();

        var resultat = await contexte.Service.ChangerRoleAsync("fantome", Roles.Membre);

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("utilisateur-introuvable");
    }

    [Fact]
    public async Task UtilisateurDesactiverAsyncDesactiveEtRevoqueLesJetons()
    {
        var contexte = CreerContexte();
        contexte.Utilisateurs.Ajouter(DonneesEssai.Utilisateur());
        await contexte.RefreshTokens.EnregistrerAsync(new RefreshToken(
            Guid.NewGuid(), "membre-1", "empreinte-1", DonneesEssai.Maintenant.AddDays(7), Guid.NewGuid()));

        var resultat = await contexte.Service.DesactiverAsync("membre-1");

        resultat.EstSucces.ShouldBeTrue();
        var utilisateur = await contexte.Utilisateurs.TrouverParIdAsync("membre-1");
        utilisateur!.Actif.ShouldBeFalse();
        contexte.RefreshTokens.Jetons.ShouldAllBe(jeton => jeton.Revoque != null);
    }

    [Fact]
    public async Task UtilisateurDesactiverAsyncIntrouvableRefuse()
    {
        var contexte = CreerContexte();

        var resultat = await contexte.Service.DesactiverAsync("fantome");

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("utilisateur-introuvable");
    }

    [Fact]
    public async Task UtilisateurReactiverAsyncSucces()
    {
        var contexte = CreerContexte();
        contexte.Utilisateurs.Ajouter(DonneesEssai.Utilisateur("membre-1", actif: false));

        var resultat = await contexte.Service.ReactiverAsync("membre-1");

        resultat.EstSucces.ShouldBeTrue();
        var utilisateur = await contexte.Utilisateurs.TrouverParIdAsync("membre-1");
        utilisateur!.Actif.ShouldBeTrue();
    }

    [Fact]
    public async Task UtilisateurReactiverAsyncIntrouvableRefuse()
    {
        var contexte = CreerContexte();

        var resultat = await contexte.Service.ReactiverAsync("fantome");

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("utilisateur-introuvable");
    }

    private static TestContexte CreerContexte()
    {
        var utilisateurs = new FakeUtilisateurRepository();
        var refreshTokens = new FakeRefreshTokenStore(new FakeClock(DonneesEssai.Maintenant));

        return new TestContexte(
            utilisateurs,
            refreshTokens,
            new AdminService(utilisateurs, refreshTokens));
    }

    private sealed record TestContexte(
        FakeUtilisateurRepository Utilisateurs,
        FakeRefreshTokenStore RefreshTokens,
        AdminService Service);
}
