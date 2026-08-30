using Sparkrock.Attendance.Domain.Students;

namespace Sparkrock.Attendance.Application.Abstractions.Persistence;

public interface IStudentRepository
{
    Task<Student?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<Student>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);
}
