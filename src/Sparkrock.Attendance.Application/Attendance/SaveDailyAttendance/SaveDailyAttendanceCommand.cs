using Sparkrock.Attendance.Application.Abstractions.Messaging;

namespace Sparkrock.Attendance.Application.Attendance.SaveDailyAttendance;

/// <summary>
/// Records (creates or amends) the attendance marking for a set of students on one day at one
/// school. The batch is atomic: if any entry is invalid the whole request is rejected and
/// nothing is written (the legacy proc committed row-by-row).
/// </summary>
public sealed record SaveDailyAttendanceCommand : IRequest<SaveDailyAttendanceResult>
{
    public Guid SchoolId { get; init; }

    public DateOnly Date { get; init; }

    public IReadOnlyList<SaveDailyAttendanceEntry> Entries { get; init; } = [];
}

/// <summary>One student's marking within a <see cref="SaveDailyAttendanceCommand"/>.</summary>
public sealed record SaveDailyAttendanceEntry
{
    public Guid StudentId { get; init; }

    /// <summary>Attendance code value (e.g. <c>P</c>, <c>A</c>, <c>E</c>). Required — there is no implicit "present".</summary>
    public string Code { get; init; } = string.Empty;

    public int MinutesLate { get; init; }

    public string? Note { get; init; }
}
