namespace MediaLib.Infrastructure.Data.Repositories;

using MediaLib.Application.Ports;
using MediaLib.Domain.Entities;
using Microsoft.EntityFrameworkCore;

public sealed class EfAmendeRepository : IAmendeRepository
{
    private readonly AppDbContext _db;

    public EfAmendeRepository(AppDbContext db) => _db = db;

    public Task<Amende?> TrouverParIdAsync(int id, CancellationToken ct = default) =>
        _db.Amendes.FirstOrDefaultAsync(amende => amende.Id == id, ct);

    public Task<List<Amende>> ParUtilisateurAsync(
        string utilisateurId,
        CancellationToken ct = default) =>
        _db.Amendes
            .AsNoTracking()
            .Where(amende => amende.UtilisateurId == utilisateurId)
            .ToListAsync(ct);

    public Task<List<Amende>> ListeAsync(CancellationToken ct = default) =>
        _db.Amendes.AsNoTracking().ToListAsync(ct);

    public Task<int> CompterImpayeesAsync(CancellationToken ct = default) =>
        _db.Amendes.CountAsync(
            amende => amende.Statut == StatutAmende.Impayee,
            ct);

    public async Task<int> SommeImpayeeCentimesAsync(CancellationToken ct = default) =>
        await _db.Amendes
            .Where(amende => amende.Statut == StatutAmende.Impayee)
            .SumAsync(amende => (int?)amende.MontantCentimes, ct)
            .ConfigureAwait(false)
        ?? 0;

    public Task AjouterAsync(Amende amende, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(amende);
        _db.Amendes.Add(amende);
        return Task.CompletedTask;
    }
}
