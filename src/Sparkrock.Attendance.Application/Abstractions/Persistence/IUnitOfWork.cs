namespace Sparkrock.Attendance.Application.Abstractions.Persistence;

/// <summary>Transactional boundary for a use case. The legacy save proc had none.</summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Detaches all tracked entities. Used to discard a failed attempt before retrying inside a
    /// transaction (e.g. after a losing race on the unique <c>(student, date)</c> constraint).
    /// </summary>
    void DiscardTrackedChanges();

    /// <summary>
    /// Runs <paramref name="operation"/> inside a database transaction, using the provider's
    /// execution strategy (transient-fault retries on SQL Server). The operation is expected to
    /// call <see cref="SaveChangesAsync"/> itself.
    /// </summary>
    Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken cancellationToken);
}
