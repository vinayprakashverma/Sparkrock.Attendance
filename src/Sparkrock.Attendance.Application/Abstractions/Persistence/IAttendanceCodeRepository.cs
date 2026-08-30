using Sparkrock.Attendance.Domain.Attendance;

namespace Sparkrock.Attendance.Application.Abstractions.Persistence;

public interface IAttendanceCodeRepository
{
    /// <summary>Active codes matching the supplied values, keyed by upper-cased code (ordinal-ignore-case).</summary>
    Task<IReadOnlyDictionary<string, AttendanceCode>> GetActiveByValuesAsync(
        IReadOnlyCollection<string> codeValues,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<AttendanceCode>> GetAllAsync(CancellationToken cancellationToken);
}
