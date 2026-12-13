namespace MediaLib.Infrastructure.Assistant;

using MediaLib.Application.Ports;
using MediaLib.Domain.Entities;
using MediaLib.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

public sealed class EfAssistantIndexStore(AppDbContext db) : IAssistantIndexStore
{
    public Task<IReadOnlyList<AssistantIndexChunk>> ListerActifsAsync(int maximum, CancellationToken ct = default) =>
        ListerAsync(db.AssistantIndexChunks.Where(c => c.Actif).Take(maximum), ct);

    public Task<IReadOnlyList<AssistantIndexChunk>> ListerTousAsync(CancellationToken ct = default) =>
        ListerAsync(db.AssistantIndexChunks, ct);

    public async Task RemplacerAsync(IReadOnlyList<AssistantIndexChunk> chunks, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(chunks);

        // Remplacement atomique : les fragments existants conservent identité et vecteur.
        // Une erreur (contrainte, fournisseur, annulation) restaure l'index précédent.
        await using var transaction = await db.Database.BeginTransactionAsync(ct).ConfigureAwait(false);
        try
        {
            var existants = await db.AssistantIndexChunks.ToListAsync(ct).ConfigureAwait(false);
            var parSource = existants.ToDictionary(chunk => (chunk.TypeSource, chunk.SourceId));
            var sourcesConservees = new HashSet<(string TypeSource, string SourceId)>();

            foreach (var fragment in chunks)
            {
                var cle = (fragment.TypeSource, fragment.SourceId);
                sourcesConservees.Add(cle);
                if (parSource.TryGetValue(cle, out var existant))
                {
                    existant.MettreAJour(
                        fragment.Titre,
                        fragment.Contenu,
                        fragment.Url,
                        fragment.ContenuHash,
                        fragment.Vecteur,
                        fragment.MisAJourLe);
                }
                else
                {
                    db.AssistantIndexChunks.Add(fragment);
                }
            }

            foreach (var obsolete in existants.Where(
                         chunk => !sourcesConservees.Contains((chunk.TypeSource, chunk.SourceId))))
            {
                db.AssistantIndexChunks.Remove(obsolete);
            }

            await db.SaveChangesAsync(ct).ConfigureAwait(false);
            await transaction.CommitAsync(ct).ConfigureAwait(false);
        }
        catch
        {
            await transaction.RollbackAsync(ct).ConfigureAwait(false);
            throw;
        }
    }

    public async Task MarquerEtatAsync(
        DateTimeOffset horodatage,
        int nombreChunks,
        string statut,
        string? erreur,
        CancellationToken ct = default)
    {
        var etat = await db.AssistantIndexStates
            .FirstOrDefaultAsync(s => s.Id == 1, ct)
            .ConfigureAwait(false);
        if (etat is null)
        {
            etat = new AssistantIndexState(horodatage, nombreChunks, statut, erreur);
            db.AssistantIndexStates.Add(etat);
        }
        else
        {
            etat.MettreAJour(horodatage, nombreChunks, statut, erreur);
        }

        await db.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    public async Task<(DateTimeOffset? DerniereIndexation, int NombreChunks, string? Statut)> EtatAsync(CancellationToken ct = default)
    {
        var etat = await db.AssistantIndexStates
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == 1, ct)
            .ConfigureAwait(false);
        return etat is null ? (null, 0, null) : (etat.DerniereIndexation, etat.NombreChunks, etat.Statut);
    }

    private static async Task<IReadOnlyList<AssistantIndexChunk>> ListerAsync(
        IQueryable<AssistantIndexChunk> requete,
        CancellationToken ct) =>
        await requete
            .AsNoTracking()
            .OrderBy(c => c.TypeSource)
            .ThenBy(c => c.SourceId)
            .ToListAsync(ct)
            .ConfigureAwait(false);
}
