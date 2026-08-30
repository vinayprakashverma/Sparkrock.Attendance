using Microsoft.EntityFrameworkCore;
using Sparkrock.Attendance.Application.Abstractions.Persistence;
using Sparkrock.Attendance.Domain.Attendance;
using Sparkrock.Attendance.Domain.ChronicAbsence;

namespace Sparkrock.Attendance.Infrastructure.Persistence.Repositories;

internal sealed class AttendanceRecordRepository(ApplicationDbContext dbContext) : IAttendanceRecordRepository
{
    public async Task<IReadOnlyDictionary<Guid, AttendanceRecord>> GetForStudentsOnDateAsync(
        IReadOnlyCollection<Guid> studentIds,
        DateOnly onDate,
        CancellationToken cancellationToken)
    {
        if (studentIds.Count == 0)
        {
            return new Dictionary<Guid, AttendanceRecord>();
        }

        var ids = studentIds.Distinct().ToArray();

        // Tracked: callers amend these records in place.
        var records = await dbContext.AttendanceRecords
            .Where(r => r.Date == onDate && ids.Contains(r.StudentId))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return records.ToDictionary(r => r.StudentId);
    }

    public async Task<IReadOnlyList<AttendanceRecord>> GetHistoryAsync(
        Guid studentId,
        DateOnly fromInclusive,
        DateOnly toInclusive,
        CancellationToken cancellationToken)
        => await dbContext.AttendanceRecords
            .AsNoTracking()
            .Where(r => r.StudentId == studentId && r.Date >= fromInclusive && r.Date <= toInclusive)
            .OrderByDescending(r => r.Date)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

    public async Task<AbsenceTally> GetAbsenceTallyAsync(
        Guid studentId,
        DateOnly fromInclusive,
        DateOnly toInclusive,
        CancellationToken cancellationToken)
    {
        // Counts are computed in the database (indexed COUNTs over IX_StudentAttendance_StudentId_Date),
        // never by loading rows — the legacy proc recounted the whole history per submitted row.
        var scoped = dbContext.AttendanceRecords
            .AsNoTracking()
            .Where(r => r.StudentId == studentId && r.Date >= fromInclusive && r.Date <= toInclusive);

        var excused = await scoped.CountAsync(r => r.IsAbsence && r.IsExcused, cancellationToken).ConfigureAwait(false);
        var unexcused = await scoped.CountAsync(r => r.IsAbsence && !r.IsExcused, cancellationToken).ConfigureAwait(false);
        var recorded = await scoped.CountAsync(cancellationToken).ConfigureAwait(false);

        return new AbsenceTally(excused, unexcused, recorded);
    }

    public void Add(AttendanceRecord record) => dbContext.AttendanceRecords.Add(record);
}
