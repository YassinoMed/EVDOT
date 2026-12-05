namespace MediaLib.Infrastructure.Data;

using MediaLib.Application.Ports;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

public sealed class EfTransactionManager : ITransactionManager
{
    private readonly AppDbContext _db;

    public EfTransactionManager(AppDbContext db) => _db = db;

    public async Task<ITransactionScope> BeginTransactionAsync(CancellationToken ct = default)
    {
        var transaction = await _db.Database.BeginTransactionAsync(ct).ConfigureAwait(false);
        return new EfTransactionScope(transaction);
    }

    public async Task<ITransactionScope> BeginSerializableTransactionAsync(CancellationToken ct = default)
    {
        // Même niveau d'isolation que BeginTransactionAsync (niveau par défaut du provider).
        var transaction = await _db.Database.BeginTransactionAsync(ct).ConfigureAwait(false);
        return new EfTransactionScope(transaction);
    }

    private sealed class EfTransactionScope : ITransactionScope
    {
        private readonly IDbContextTransaction _transaction;
        private bool _terminee;

        public EfTransactionScope(IDbContextTransaction transaction) => _transaction = transaction;

        public async Task CommitAsync(CancellationToken ct = default)
        {
            if (_terminee)
            {
                return;
            }

            await _transaction.CommitAsync(ct).ConfigureAwait(false);
            _terminee = true;
        }

        public async Task RollbackAsync(CancellationToken ct = default)
        {
            if (_terminee)
            {
                return;
            }

            await _transaction.RollbackAsync(ct).ConfigureAwait(false);
            _terminee = true;
        }

        public ValueTask DisposeAsync() => _transaction.DisposeAsync();
    }
}
