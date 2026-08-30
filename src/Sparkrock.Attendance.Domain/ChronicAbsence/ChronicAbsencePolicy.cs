using Sparkrock.Attendance.Domain.Common;

namespace Sparkrock.Attendance.Domain.ChronicAbsence;

/// <summary>
/// The rule for deciding whether a student is chronically absent. The legacy system used an
/// absolute count of absence days with a per-school threshold (default 10); that is modelled
/// here. A percentage-of-enrolled-days policy (the more common statutory definition) can be
/// added as a second <see cref="IChronicAbsenceCalculator"/> without touching callers.
/// </summary>
/// <param name="AbsenceDayThreshold">
/// Absence days in the school year at or above which the student is chronically absent.
/// </param>
public readonly record struct ChronicAbsencePolicy(int AbsenceDayThreshold)
{
    public const int DefaultAbsenceDayThreshold = 10;

    public static ChronicAbsencePolicy Default => new(DefaultAbsenceDayThreshold);

    public int AbsenceDayThreshold { get; } =
        Guard.AgainstOutOfRange(AbsenceDayThreshold, 1, 365, "chronic_absence.invalid_threshold");
}
