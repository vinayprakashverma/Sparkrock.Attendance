using Sparkrock.Attendance.Application.Abstractions.Messaging;

namespace Sparkrock.Attendance.Application.Attendance.GetAttendanceHistory;

/// <summary>
/// Returns a student's day-by-day attendance for a period. If <see cref="From"/>/<see cref="To"/>
/// are supplied they take precedence; otherwise the period is the named <see cref="SchoolYear"/>,
/// defaulting to the school year that contains "today".
/// </summary>
public sealed record GetAttendanceHistoryQuery : IRequest<AttendanceHistoryResponse>
{
    public Guid StudentId { get; init; }

    public string? SchoolYear { get; init; }

    public DateOnly? From { get; init; }

    public DateOnly? To { get; init; }
}
