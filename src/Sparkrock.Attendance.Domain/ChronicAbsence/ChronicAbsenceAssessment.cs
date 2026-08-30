using Sparkrock.Attendance.Domain.SchoolCalendar;

namespace Sparkrock.Attendance.Domain.ChronicAbsence;

/// <summary>The outcome of evaluating a student's absences against a <see cref="ChronicAbsencePolicy"/>.</summary>
public sealed record ChronicAbsenceAssessment
{
    public required SchoolYear SchoolYear { get; init; }

    public required bool IsChronicallyAbsent { get; init; }

    public required int AbsenceDays { get; init; }

    public required int ExcusedAbsenceDays { get; init; }

    public required int UnexcusedAbsenceDays { get; init; }

    public required int RecordedDays { get; init; }

    /// <summary>The threshold that was applied (absence days).</summary>
    public required int ThresholdDays { get; init; }

    /// <summary>Absence days remaining before the student crosses the threshold; 0 once reached.</summary>
    public int DaysUntilChronic => Math.Max(0, ThresholdDays - AbsenceDays);

    /// <summary>
    /// Absence rate over days with a recorded marking, 0-1, rounded to 4 dp.
    /// Informational only — the current policy is count-based, not rate-based.
    /// </summary>
    public decimal? AbsenceRate => RecordedDays == 0
        ? null
        : Math.Round((decimal)AbsenceDays / RecordedDays, 4);
}
