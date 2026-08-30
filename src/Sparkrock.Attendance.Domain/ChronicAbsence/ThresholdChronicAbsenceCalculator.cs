using Sparkrock.Attendance.Domain.SchoolCalendar;

namespace Sparkrock.Attendance.Domain.ChronicAbsence;

/// <summary>
/// Count-based chronic-absence rule, preserving legacy semantics: a student is chronically
/// absent once their <em>total</em> absence days in the school year reach the school's
/// threshold (<c>&gt;=</c>, excused and unexcused counted alike).
/// </summary>
public sealed class ThresholdChronicAbsenceCalculator : IChronicAbsenceCalculator
{
    public ChronicAbsenceAssessment Assess(AbsenceTally tally, ChronicAbsencePolicy policy, SchoolYear schoolYear)
    {
        var threshold = policy.AbsenceDayThreshold;

        return new ChronicAbsenceAssessment
        {
            SchoolYear = schoolYear,
            AbsenceDays = tally.TotalAbsenceDays,
            ExcusedAbsenceDays = tally.ExcusedAbsenceDays,
            UnexcusedAbsenceDays = tally.UnexcusedAbsenceDays,
            RecordedDays = tally.RecordedDays,
            ThresholdDays = threshold,
            IsChronicallyAbsent = tally.TotalAbsenceDays >= threshold,
        };
    }
}
