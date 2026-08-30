namespace Sparkrock.Attendance.Application.Attendance.SaveDailyAttendance;

public sealed record SaveDailyAttendanceResult
{
    public required Guid SchoolId { get; init; }

    public required DateOnly Date { get; init; }

    public required int Created { get; init; }

    public required int Updated { get; init; }

    public required IReadOnlyList<SavedAttendanceLine> Entries { get; init; }
}

public sealed record SavedAttendanceLine
{
    public required Guid StudentId { get; init; }

    public required string Code { get; init; }

    /// <summary><c>created</c> or <c>updated</c>.</summary>
    public required string Outcome { get; init; }
}
