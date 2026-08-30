namespace Sparkrock.Attendance.Application.Attendance.GetChronicAbsenceStatus;

public sealed record ChronicAbsenceStatusResponse
{
    public required Guid StudentId { get; init; }

    public required string SchoolYear { get; init; }

    public required bool IsChronicallyAbsent { get; init; }

    public required int AbsenceDays { get; init; }

    public required int ExcusedAbsenceDays { get; init; }

    public required int UnexcusedAbsenceDays { get; init; }

    public required int RecordedDays { get; init; }

    public required int ThresholdDays { get; init; }

    public required int DaysUntilChronic { get; init; }

    /// <summary>Absence rate over recorded days (0-1). Informational; the rule is count-based.</summary>
    public required decimal? AbsenceRate { get; init; }
}
