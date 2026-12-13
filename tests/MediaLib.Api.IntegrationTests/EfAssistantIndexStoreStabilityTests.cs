namespace MediaLib.Api.IntegrationTests;

using MediaLib.Domain.Entities;
using MediaLib.Infrastructure.Assistant;
using MediaLib.Infrastructure.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Xunit;

public sealed class EfAssistantIndexStoreStabilityTests : IDisposable
{
    private readonly SqliteConnection _connexion;
    private readonly AppDbContext _db;
    private readonly EfAssistantIndexStore _store;

    public EfAssistantIndexStoreStabilityTests()
    {
        _connexion = new SqliteConnection("Data Source=:memory:");
        _connexion.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connexion)
            .Options;
        _db = new AppDbContext(options);
        _db.Database.EnsureCreated();
        _store = new EfAssistantIndexStore(_db);
    }

    [Fact]
    public async Task RemplacerConserveIdsVecteursEtSupprimeLesObsoletesAtomiquement()
    {
        var existant = CreerFragment("livre", "1", "Dune", [0.1f, 0.2f]);
        var obsolete = CreerFragment("livre", "obsolete", "Ancien livre", [0.3f, 0.4f]);
        _db.AssistantIndexChunks.AddRange(existant, obsolete);
        await _db.SaveChangesAsync();
        var idInitial = existant.Id;
        var vecteurInitial = existant.Vecteur;

        var remplacant = CreerFragment("livre", "1", "Dune révisé", vecteurInitial);
        await _store.RemplacerAsync([remplacant]);

        var fragments = await _db.AssistantIndexChunks.AsNoTracking().ToListAsync();
        fragments.Count.ShouldBe(1);
        fragments[0].Id.ShouldBe(idInitial);
        fragments[0].Titre.ShouldBe("Dune révisé");
        fragments[0].Vecteur.ShouldBe(vecteurInitial);
        fragments[0].Actif.ShouldBeTrue();
    }

    [Fact]
    public async Task UneViolationUniquePendantLeRemplacementConserveLindexPrecedent()
    {
        var existant = CreerFragment("livre", "1", "Dune", [0.1f, 0.2f]);
        _db.AssistantIndexChunks.Add(existant);
        await _db.SaveChangesAsync();

        var premierDoublon = CreerFragment("livre", "doublon", "Premier", [0.3f]);
        var secondDoublon = CreerFragment("livre", "doublon", "Second", [0.4f]);

        await Should.ThrowAsync<DbUpdateException>(() =>
            _store.RemplacerAsync([premierDoublon, secondDoublon]));

        var fragments = await _db.AssistantIndexChunks.AsNoTracking().ToListAsync();
        fragments.Count.ShouldBe(1);
        fragments[0].Id.ShouldBe(existant.Id);
        fragments[0].Titre.ShouldBe("Dune");
        fragments[0].Vecteur.ShouldBe(existant.Vecteur);
    }

    private static AssistantIndexChunk CreerFragment(
        string type,
        string sourceId,
        string titre,
        float[] vecteur) =>
        new(
            Guid.NewGuid(),
            type,
            sourceId,
            titre,
            $"Contenu de {titre}",
            $"/livres/{sourceId}",
            $"hash-{titre}",
            vecteur,
            new DateTimeOffset(2026, 12, 13, 12, 0, 0, TimeSpan.Zero));

    public void Dispose()
    {
        _db.Dispose();
        _connexion.Dispose();
    }
}
