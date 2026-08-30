using Sparkrock.Attendance.Domain.Attendance;
using Sparkrock.Attendance.Domain.ChronicAbsence;

namespace Sparkrock.Attendance.Application.Abstractions.Persistence;

public interface IAttendanceRecordRepository
{
    /// <summary>Existing records for the given students on one date, keyed by student id. One query.</summary>
    Task<IReadOnlyDictionary<Guid, AttendanceRecord>> GetForStudentsOnDateAsync(
        IReadOnlyCollection<Guid> studentIds,
        DateOnly onDate,
        CancellationToken cancellationToken);

    /// <summary>A student's records within an inclusive date range, most recent first.</summary>
    Task<IReadOnlyList<AttendanceRecord>> GetHistoryAsync(
        Guid studentId,
        DateOnly fromInclusive,
        DateOnly toInclusive,
        CancellationToken cancellationToken);

    /// <summary>Grouped absence counts for a student within an inclusive date range. Computed in the database.</summary>
    Task<AbsenceTally> GetAbsenceTallyAsync(
        Guid studentId,
        DateOnly fromInclusive,
        DateOnly toInclusive,
        CancellationToken cancellationToken);

    void Add(AttendanceRecord record);
}
