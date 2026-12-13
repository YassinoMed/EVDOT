namespace MediaLib.Application.Tests;

using MediaLib.Application.Services;
using MediaLib.Application.Tests.Fakes;
using MediaLib.Domain.Entities;
using MediaLib.Shared.Dto;
using Shouldly;
using Xunit;

public sealed class JournalAuditCrudTests
{
    [Fact]
    public async Task AuditRechercherAsyncPageInvalideRefusee()
    {
        var contexte = CreerContexte();

        var pageZero = await contexte.Service.RechercherAsync(new JournalAuditFiltre(Page: 0, Taille: 50));
        var tailleExces = await contexte.Service.RechercherAsync(new JournalAuditFiltre(Page: 1, Taille: 500));

        pageZero.EstSucces.ShouldBeFalse();
        pageZero.Erreur!.Code.ShouldBe("parametre-invalide");
        tailleExces.EstSucces.ShouldBeFalse();
        tailleExces.Erreur!.Code.ShouldBe("parametre-invalide");
    }

    [Fact]
    public async Task AuditRechercherAsyncPlageInvalideRefusee()
    {
        var contexte = CreerContexte();

        var resultat = await contexte.Service.RechercherAsync(new JournalAuditFiltre(
            Du: DonneesEssai.Maintenant,
            Au: DonneesEssai.Maintenant.AddDays(-1)));

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("parametre-invalide");
    }

    [Fact]
    public async Task AuditRechercherAsyncFiltreParActionEtPage()
    {
        var contexte = CreerContexte();
        contexte.Uow.JournalAuditItems.Add(CreerEntree(1, "POST /api/livres", DonneesEssai.Maintenant));
        contexte.Uow.JournalAuditItems.Add(CreerEntree(2, "POST /api/amendes", DonneesEssai.Maintenant));
        contexte.Uow.JournalAuditItems.Add(CreerEntree(
            3, "POST /api/livres", DonneesEssai.Maintenant.AddMinutes(1)));

        var filtres = await contexte.Service.RechercherAsync(new JournalAuditFiltre(
            Action: "livres", Page: 1, Taille: 1));

        filtres.EstSucces.ShouldBeTrue();
        filtres.Valeur!.Total.ShouldBe(2);
        filtres.Valeur.Items.ShouldHaveSingleItem();
        filtres.Valeur.Items[0].Action.ShouldContain("livres");
    }

    [Fact]
    public async Task AuditRechercherAsyncFiltreParUtilisateur()
    {
        var contexte = CreerContexte();
        contexte.Uow.JournalAuditItems.Add(CreerEntree(1, "POST /api/emprunts", DonneesEssai.Maintenant, "membre-1"));
        contexte.Uow.JournalAuditItems.Add(CreerEntree(2, "POST /api/emprunts", DonneesEssai.Maintenant, "membre-2"));

        var resultat = await contexte.Service.RechercherAsync(new JournalAuditFiltre(
            UtilisateurId: "membre-2", Page: 1, Taille: 50));

        resultat.EstSucces.ShouldBeTrue();
        resultat.Valeur!.Total.ShouldBe(1);
        resultat.Valeur.Items[0].UtilisateurId.ShouldBe("membre-2");
    }

    [Fact]
    public async Task AuditRechercherAsyncFiltreParPlageDeDates()
    {
        var contexte = CreerContexte();
        contexte.Uow.JournalAuditItems.Add(CreerEntree(1, "POST /api/livres", DonneesEssai.Maintenant.AddDays(-3)));
        contexte.Uow.JournalAuditItems.Add(CreerEntree(2, "POST /api/livres", DonneesEssai.Maintenant));

        var resultat = await contexte.Service.RechercherAsync(new JournalAuditFiltre(
            Du: DonneesEssai.Maintenant.AddDays(-1),
            Au: DonneesEssai.Maintenant.AddDays(1),
            Page: 1,
            Taille: 50));

        resultat.EstSucces.ShouldBeTrue();
        resultat.Valeur!.Total.ShouldBe(1);
        resultat.Valeur.Items[0].Id.ShouldBe(2);
    }

    private static JournalAudit CreerEntree(int id, string action, DateTimeOffset date, string? utilisateurId = "membre-1") =>
        new(id, utilisateurId, action, "RequeteHttp", null, "statut=200", date, "::1");

    private static TestContexte CreerContexte()
    {
        var uow = new FakeUnitOfWork();

        return new TestContexte(uow, new JournalAuditService(uow));
    }

    private sealed record TestContexte(FakeUnitOfWork Uow, JournalAuditService Service);
}
