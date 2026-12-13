namespace MediaLib.Application.Tests;

using MediaLib.Application.Services;
using MediaLib.Application.Tests.Fakes;
using MediaLib.Domain.Entities;
using MediaLib.Shared.Dto;
using Shouldly;
using Xunit;

public sealed class AvisCrudTests
{
    [Fact]
    public async Task AvisPublierAsyncSuccesPasseEnModeration()
    {
        var contexte = CreerContexte();
        contexte.Uow.LivreItems.Add(DonneesEssai.Livre(1));
        contexte.Utilisateurs.Ajouter(DonneesEssai.Utilisateur());
        contexte.Uow.EmpruntItems.Add(new Emprunt(10, 1, "membre-1", DonneesEssai.Maintenant.AddDays(-2)));

        var resultat = await contexte.Service.PublierAsync(1, "membre-1", new AvisCreer
        {
            Note = 4,
            Commentaire = "  Un classique.  ",
        });

        resultat.EstSucces.ShouldBeTrue();
        resultat.Valeur!.Statut.ShouldBe("EnAttente");
        resultat.Valeur.Commentaire.ShouldBe("Un classique.");
        contexte.Uow.AvisItems.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task AvisPublierAsyncSansEmpruntRefuse()
    {
        var contexte = CreerContexte();
        contexte.Uow.LivreItems.Add(DonneesEssai.Livre(1));
        contexte.Utilisateurs.Ajouter(DonneesEssai.Utilisateur());

        var resultat = await contexte.Service.PublierAsync(1, "membre-1", new AvisCreer { Note = 5 });

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("avis-non-eligible");
    }

    [Fact]
    public async Task AvisPublierAsyncDoublonRefuse()
    {
        var contexte = CreerContexte();
        contexte.Uow.LivreItems.Add(DonneesEssai.Livre(1));
        contexte.Utilisateurs.Ajouter(DonneesEssai.Utilisateur());
        contexte.Uow.EmpruntItems.Add(new Emprunt(10, 1, "membre-1", DonneesEssai.Maintenant.AddDays(-2)));
        await contexte.Service.PublierAsync(1, "membre-1", new AvisCreer { Note = 4 });

        var second = await contexte.Service.PublierAsync(1, "membre-1", new AvisCreer { Note = 5 });

        second.EstSucces.ShouldBeFalse();
        second.Erreur!.Code.ShouldBe("avis-deja-existe");
    }

    [Fact]
    public async Task AvisPublierAsyncNoteInvalideRefusee()
    {
        var contexte = CreerContexte();
        contexte.Uow.LivreItems.Add(DonneesEssai.Livre(1));
        contexte.Utilisateurs.Ajouter(DonneesEssai.Utilisateur());
        contexte.Uow.EmpruntItems.Add(new Emprunt(10, 1, "membre-1", DonneesEssai.Maintenant.AddDays(-2)));

        var resultat = await contexte.Service.PublierAsync(1, "membre-1", new AvisCreer { Note = 6 });

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur!.Code.ShouldBe("avis-note-invalide");
    }

    [Fact]
    public async Task AvisApprouverAsyncPublieEtNotifie()
    {
        var contexte = CreerContexte();
        contexte.Uow.LivreItems.Add(DonneesEssai.Livre(1));
        contexte.Utilisateurs.Ajouter(DonneesEssai.Utilisateur());
        contexte.Uow.AvisItems.Add(new Avis(1, 1, "membre-1", 4, "Superbe", DonneesEssai.Maintenant));

        var resultat = await contexte.Service.ApprouverAsync(1, "biblio-1");

        resultat.EstSucces.ShouldBeTrue();
        contexte.Uow.AvisItems[0].Statut.ShouldBe(StatutAvis.Approuve);
        contexte.Uow.AvisItems[0].ModerePar.ShouldBe("biblio-1");
        contexte.Uow.NotificationItems.ShouldContain(notification =>
            notification.UtilisateurId == "membre-1"
            && notification.Type == TypeNotification.AvisModere);
    }

    [Fact]
    public async Task AvisRefuserAsyncNotifieEtInvalide()
    {
        var contexte = CreerContexte();
        contexte.Utilisateurs.Ajouter(DonneesEssai.Utilisateur());
        contexte.Uow.AvisItems.Add(new Avis(1, 1, "membre-1", 2, null, DonneesEssai.Maintenant));

        var resultat = await contexte.Service.RefuserAsync(1, "biblio-1");

        resultat.EstSucces.ShouldBeTrue();
        contexte.Uow.AvisItems[0].Statut.ShouldBe(StatutAvis.Refuse);
        contexte.Uow.NotificationItems.ShouldContain(notification =>
            notification.UtilisateurId == "membre-1");
    }

    [Fact]
    public async Task AvisApprouverAsyncDejaModereRefuse()
    {
        var contexte = CreerContexte();
        contexte.Utilisateurs.Ajouter(DonneesEssai.Utilisateur());
        contexte.Uow.AvisItems.Add(new Avis(1, 1, "membre-1", 4, null, DonneesEssai.Maintenant));
        await contexte.Service.ApprouverAsync(1, "biblio-1");

        var second = await contexte.Service.ApprouverAsync(1, "biblio-1");

        second.EstSucces.ShouldBeFalse();
        second.Erreur!.Code.ShouldBe("avis-deja-modere");
    }

    [Fact]
    public async Task AvisParLivreAsyncNExposeQueLesApprouves()
    {
        var contexte = CreerContexte();
        contexte.Uow.AvisItems.Add(new Avis(1, 1, "membre-1", 4, "Bien", DonneesEssai.Maintenant));
        await contexte.Service.ApprouverAsync(1, "biblio-1");
        contexte.Uow.AvisItems.Add(new Avis(2, 1, "membre-2", 1, null, DonneesEssai.Maintenant));

        var avis = await contexte.Service.ParLivreAsync(1);

        avis.Count.ShouldBe(1);
        avis[0].Statut.ShouldBe("Approuve");
    }

    [Fact]
    public async Task AvisRechercherAsyncFiltreParStatut()
    {
        var contexte = CreerContexte();
        contexte.Uow.AvisItems.Add(new Avis(1, 1, "membre-1", 4, "Bien", DonneesEssai.Maintenant));
        contexte.Uow.AvisItems.Add(new Avis(2, 2, "membre-2", 5, null, DonneesEssai.Maintenant));

        var (itemsEnAttente, totalEnAttente) = await contexte.Service.RechercherAsync("EnAttente", 1, 20);
        var (itemsApprouves, totalApprouves) = await contexte.Service.RechercherAsync("Approuve", 1, 20);

        totalEnAttente.ShouldBe(2);
        totalApprouves.ShouldBe(0);
        itemsEnAttente.Count.ShouldBe(2);
        itemsApprouves.ShouldBeEmpty();
    }

    private static TestContexte CreerContexte()
    {
        var uow = new FakeUnitOfWork();
        var utilisateurs = new FakeUtilisateurRepository();
        var clock = new FakeClock(DonneesEssai.Maintenant);

        return new TestContexte(uow, utilisateurs, new AvisService(uow, utilisateurs, clock));
    }

    private sealed record TestContexte(
        FakeUnitOfWork Uow,
        FakeUtilisateurRepository Utilisateurs,
        AvisService Service);
}
