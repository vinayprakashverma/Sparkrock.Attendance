namespace Sparkrock.Attendance.Application.Attendance.GetAttendanceHistory;

public sealed record AttendanceHistoryResponse
{
    public required Guid StudentId { get; init; }

    public required string SchoolYear { get; init; }

    public required DateOnly FromDate { get; init; }

    public required DateOnly ToDate { get; init; }

    public required int RecordedDays { get; init; }

    public required int AbsenceDays { get; init; }

    public required int ExcusedAbsenceDays { get; init; }

    public required int UnexcusedAbsenceDays { get; init; }

    public required int LateArrivals { get; init; }

    public required IReadOnlyList<AttendanceHistoryDay> Days { get; init; }
}

public sealed record AttendanceHistoryDay
{
    public required DateOnly Date { get; init; }

    public required string Code { get; init; }

    public required string? Description { get; init; }

    public required bool IsAbsence { get; init; }

    public required bool IsExcused { get; init; }

    public required int MinutesLate { get; init; }

    public required string? Note { get; init; }

    public required DateTimeOffset RecordedAtUtc { get; init; }

    public required DateTimeOffset? LastModifiedAtUtc { get; init; }
}
