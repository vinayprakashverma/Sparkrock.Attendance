using Sparkrock.Attendance.Domain.Schools;

namespace Sparkrock.Attendance.Application.Abstractions.Persistence;

public interface ISchoolRepository
{
    Task<School?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
}
