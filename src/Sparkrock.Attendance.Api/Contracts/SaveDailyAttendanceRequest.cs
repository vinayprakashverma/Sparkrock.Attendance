using Sparkrock.Attendance.Application.Attendance.SaveDailyAttendance;

namespace Sparkrock.Attendance.Api.Contracts;

/// <summary>Request body for recording a day's attendance for a set of students at one school.</summary>
public sealed class SaveDailyAttendanceRequest
{
    /// <summary>The date the attendance applies to (calendar date, no time component).</summary>
    public DateOnly Date { get; init; }

    /// <summary>One entry per student. A student may appear at most once.</summary>
    public IReadOnlyList<SaveDailyAttendanceEntryRequest> Entries { get; init; } = [];

    internal SaveDailyAttendanceCommand ToCommand(Guid schoolId) => new()
    {
        SchoolId = schoolId,
        Date = Date,
        Entries = Entries
            .Select(e => new SaveDailyAttendanceEntry
            {
                StudentId = e.StudentId,
                Code = e.Code ?? string.Empty,
                MinutesLate = e.MinutesLate ?? 0,
                Note = e.Note,
            })
            .ToArray(),
    };
}

public sealed class SaveDailyAttendanceEntryRequest
{
    public Guid StudentId { get; init; }

    /// <summary>Attendance code value, e.g. <c>P</c>, <c>A</c>, <c>E</c>. Required.</summary>
    public string? Code { get; init; }

    /// <summary>Minutes the student arrived late. Optional; defaults to 0.</summary>
    public int? MinutesLate { get; init; }

    /// <summary>Optional free-text note (max 500 characters).</summary>
    public string? Note { get; init; }
}
