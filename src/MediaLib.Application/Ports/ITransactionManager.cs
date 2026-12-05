namespace MediaLib.Application.Ports;

/// <summary>Gestionnaire de transaction abstrait pour garantir l'atomicité métier.</summary>
public interface ITransactionManager
{
    Task<ITransactionScope> BeginTransactionAsync(CancellationToken ct = default);

    /// <summary>
    /// Ouvre une transaction sérialisable pour les invariants qui dépendent d'un comptage concurrent.
    /// </summary>
    Task<ITransactionScope> BeginSerializableTransactionAsync(CancellationToken ct = default);
}

/// <summary>Portée transactionnelle à valider ou annuler explicitement.</summary>
public interface ITransactionScope : IAsyncDisposable
{
    Task CommitAsync(CancellationToken ct = default);
    Task RollbackAsync(CancellationToken ct = default);
}
