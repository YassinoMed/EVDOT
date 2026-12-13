namespace MediaLib.Api.IntegrationTests;

using MediaLib.Domain.Entities;
using MediaLib.Domain.ValueObjects;
using MediaLib.Infrastructure.Data;
using MediaLib.Infrastructure.Data.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Xunit;

/// <summary>
/// Régression : sur SQLite, EF Core ne traduit pas « DateRetourPrevue &lt; @paramètre »
/// (ni ORDER BY sur DateTimeOffset). Avant correction, GET /api/emprunts?enRetard=true
/// levait InvalidOperationException → 500 → « La requête n'a pas pu être traitée » côté Blazor.
/// </summary>
public sealed class EfEmpruntRepositorySqliteTests : IDisposable
{
    private static readonly DateTimeOffset Maintenant = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    private readonly SqliteConnection _connexion;
    private readonly AppDbContext _db;

    public EfEmpruntRepositorySqliteTests()
    {
        _connexion = new SqliteConnection("Data Source=:memory:");
        _connexion.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connexion)
            .Options;
        _db = new AppDbContext(options);
        _db.Database.EnsureCreated();

        _db.Users.Add(new AppUser
        {
            Id = "membre-1",
            UserName = "membre-1",
            NormalizedUserName = "MEMBRE-1",
            Email = "membre@exemple.test",
            NormalizedEmail = "MEMBRE@EXEMPLE.TEST",
            Nom = "Membre",
            Prenom = "Essai",
            DateInscription = Maintenant,
        });
        _db.Auteurs.Add(new Auteur(1, "Herbert", "Frank", null));
        _db.Categories.Add(new Categorie(1, "Science-fiction"));
        _db.Livres.Add(new Livre(
            1, "Dune", Isbn.FromValue("9780000000001"), null, 1965, 3, 1, null, 1, 1));
        // Emprunt en retard : date d'emprunt il y a 30 jours => échéance il y a 9 jours.
        _db.Emprunts.Add(new Emprunt(0, 1, "membre-1", Maintenant.AddDays(-30)));
        // Emprunt en cours mais pas en retard.
        _db.Emprunts.Add(new Emprunt(0, 1, "membre-1", Maintenant.AddDays(-1)));
        _db.SaveChanges();
    }

    public void Dispose()
    {
        _db.Dispose();
        _connexion.Dispose();
    }

    [Fact]
    public async Task RechercherAsyncAvecFiltreEnRetardNePlantePasEtNeRetourneQueLesRetards()
    {
        var repo = new EfEmpruntRepository(_db);

        var (items, total) = await repo.RechercherAsync(1, 20, enRetard: true, Maintenant);

        total.ShouldBe(1);
        items.ShouldHaveSingleItem();
        items[0].DateRetourPrevue.ShouldBeLessThan(Maintenant);
    }

    [Fact]
    public async Task RechercherAsyncSansFiltreRetourneTousLesEmpruntsEnCours()
    {
        var repo = new EfEmpruntRepository(_db);

        var (items, total) = await repo.RechercherAsync(1, 20, enRetard: false, Maintenant);

        total.ShouldBe(2);
        items.Count.ShouldBe(2);
    }

    [Fact]
    public async Task EnRetardAsyncNeRetourneQueLEmpruntEnRetard()
    {
        var repo = new EfEmpruntRepository(_db);

        var retards = await repo.EnRetardAsync(Maintenant);

        retards.ShouldHaveSingleItem();
        retards[0].EnRetard(Maintenant).ShouldBeTrue();
    }

    [Fact]
    public async Task CompterEnRetardAsyncCompteUniquementLesRetards()
    {
        var repo = new EfEmpruntRepository(_db);

        var compte = await repo.CompterEnRetardAsync(Maintenant);

        compte.ShouldBe(1);
    }
}
