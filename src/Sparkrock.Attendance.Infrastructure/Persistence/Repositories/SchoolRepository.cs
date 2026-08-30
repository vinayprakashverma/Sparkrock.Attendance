using Microsoft.EntityFrameworkCore;
using Sparkrock.Attendance.Application.Abstractions.Persistence;
using Sparkrock.Attendance.Domain.Schools;

namespace Sparkrock.Attendance.Infrastructure.Persistence.Repositories;

internal sealed class SchoolRepository(ApplicationDbContext dbContext) : ISchoolRepository
{
    public Task<School?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        => dbContext.Schools.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
}
