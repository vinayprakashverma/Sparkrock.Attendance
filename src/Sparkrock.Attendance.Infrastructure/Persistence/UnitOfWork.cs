using Microsoft.EntityFrameworkCore;
using Sparkrock.Attendance.Application.Abstractions.Persistence;
using Sparkrock.Attendance.Application.Common.Exceptions;

namespace Sparkrock.Attendance.Infrastructure.Persistence;

internal sealed class UnitOfWork(ApplicationDbContext dbContext) : IUnitOfWork
{
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConcurrencyConflictException("A concurrent update changed one or more attendance records.", ex);
        }
        catch (DbUpdateException ex) when (PersistenceExceptions.IsUniqueConstraintViolation(ex))
        {
            throw new ConcurrencyConflictException("A concurrent insert already created an attendance record for this student and day.", ex);
        }
    }

    public void DiscardTrackedChanges() => dbContext.ChangeTracker.Clear();

    public async Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(operation);

        var strategy = dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                var result = await operation(cancellationToken).ConfigureAwait(false);
                await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
                return result;
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
                throw;
            }
        }).ConfigureAwait(false);
    }
}
