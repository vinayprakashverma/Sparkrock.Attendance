using Microsoft.EntityFrameworkCore;
using Sparkrock.Attendance.Application.Abstractions.Persistence;
using Sparkrock.Attendance.Domain.Students;

namespace Sparkrock.Attendance.Infrastructure.Persistence.Repositories;

internal sealed class StudentRepository(ApplicationDbContext dbContext) : IStudentRepository
{
    public Task<Student?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        => dbContext.Students.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Student>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken)
    {
        if (ids.Count == 0)
        {
            return [];
        }

        var distinct = ids.Distinct().ToArray();
        return await dbContext.Students
            .Where(s => distinct.Contains(s.Id))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}
