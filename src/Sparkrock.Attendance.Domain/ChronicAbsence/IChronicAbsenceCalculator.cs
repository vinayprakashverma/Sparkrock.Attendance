using Sparkrock.Attendance.Domain.SchoolCalendar;

namespace Sparkrock.Attendance.Domain.ChronicAbsence;

/// <summary>
/// Evaluates whether a student is chronically absent. Kept as an abstraction so the definition
/// (absolute count today, percentage-of-enrolled-days tomorrow) is a single, swappable decision.
/// </summary>
public interface IChronicAbsenceCalculator
{
    ChronicAbsenceAssessment Assess(AbsenceTally tally, ChronicAbsencePolicy policy, SchoolYear schoolYear);
}
