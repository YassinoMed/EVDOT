namespace MediaLib.Application.Tests;

using MediaLib.Application.Services;
using MediaLib.Application.Tests.Fakes;
using MediaLib.Domain;
using Shouldly;
using Xunit;

/// <summary>
/// Tests CRUD du domaine « Sauvegarde » (création + listage), via <see cref="SauvegardeService"/>.
/// </summary>
public sealed class SauvegardesCrudTests
{
    [Fact]
    public async Task CreerAsyncSuccesRetourneLaSauvegardeCreee()
    {
        var store = new FakeSauvegardeStore();
        var service = new SauvegardeService(store);

        var resultat = await service.CreerAsync();

        resultat.EstSucces.ShouldBeTrue();
        resultat.Valeur!.NomFichier.ShouldBe("medialib-001.db");
        resultat.Valeur.TailleOctets.ShouldBeGreaterThan(0);
        store.Sauvegardes.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task CreerAsyncEchecStockageRetourneSauvegardeImpossible()
    {
        var store = new FakeSauvegardeStore { EchoueALaCreation = true };
        var service = new SauvegardeService(store);

        var resultat = await service.CreerAsync();

        resultat.EstSucces.ShouldBeFalse();
        resultat.Erreur.ShouldBe(ErreursMetier.SauvegardeImpossible);
        resultat.Erreur!.StatutHttp.ShouldBe(409);
        store.Sauvegardes.ShouldBeEmpty();
    }

    [Fact]
    public async Task ListerAsyncRetourneToutesLesSauvegardesCreees()
    {
        var store = new FakeSauvegardeStore();
        var service = new SauvegardeService(store);
        await service.CreerAsync();
        await service.CreerAsync();
        await service.CreerAsync();

        var sauvegardes = await service.ListerAsync();

        sauvegardes.Count.ShouldBe(3);
        sauvegardes.Select(s => s.NomFichier)
            .ShouldBe(["medialib-001.db", "medialib-002.db", "medialib-003.db"]);
    }

    [Fact]
    public async Task ListerAsyncSansSauvegardeRetourneListeVide()
    {
        var service = new SauvegardeService(new FakeSauvegardeStore());

        var sauvegardes = await service.ListerAsync();

        sauvegardes.ShouldBeEmpty();
    }
}
