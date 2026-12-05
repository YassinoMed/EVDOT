namespace MediaLib.Infrastructure.Data.Repositories;

using MediaLib.Application.Ports;
using MediaLib.Domain.Entities;
using Microsoft.EntityFrameworkCore;

public sealed class EfExemplaireRepository : IExemplaireRepository
{
    private readonly AppDbContext _db;

    public EfExemplaireRepository(AppDbContext db) => _db = db;

    public Task<Exemplaire?> TrouverParIdAsync(int id, CancellationToken ct = default) =>
        _db.Exemplaires.FirstOrDefaultAsync(exemplaire => exemplaire.Id == id, ct);

    public Task<Exemplaire?> TrouverParCodeBarresAsync(
        string codeBarres,
        CancellationToken ct = default) =>
        _db.Exemplaires.FirstOrDefaultAsync(
            exemplaire => exemplaire.CodeBarres == codeBarres, ct);

    public Task<List<Exemplaire>> ParLivreAsync(int livreId, CancellationToken ct = default) =>
        _db.Exemplaires
            .AsNoTracking()
            .Where(exemplaire => exemplaire.LivreId == livreId)
            .ToListAsync(ct);

    public Task<Exemplaire?> PremierDisponibleAsync(int livreId, CancellationToken ct = default) =>
        _db.Exemplaires
            .Where(exemplaire => exemplaire.LivreId == livreId && exemplaire.Etat == EtatExemplaire.Disponible)
            .OrderBy(exemplaire => exemplaire.CodeBarres)
            .FirstOrDefaultAsync(ct);

    public Task<int> CompterParLivreAsync(int livreId, CancellationToken ct = default) =>
        _db.Exemplaires.CountAsync(exemplaire => exemplaire.LivreId == livreId, ct);

    public Task<int> CompterDisponiblesAsync(CancellationToken ct = default) =>
        _db.Exemplaires.CountAsync(
            exemplaire => exemplaire.Etat == EtatExemplaire.Disponible,
            ct);

    public Task AjouterAsync(Exemplaire exemplaire, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(exemplaire);
        _db.Exemplaires.Add(exemplaire);
        return Task.CompletedTask;
    }

    public void Supprimer(Exemplaire exemplaire)
    {
        ArgumentNullException.ThrowIfNull(exemplaire);
        _db.Exemplaires.Remove(exemplaire);
    }
}
