namespace Sparkrock.Attendance.Domain.ChronicAbsence;

/// <summary>
/// Aggregated attendance counts for one student across one school year — the input to a
/// <see cref="IChronicAbsenceCalculator"/>. Produced by the persistence layer with a single
/// grouped query rather than by loading every record (the legacy proc recounted per row).
/// </summary>
/// <param name="ExcusedAbsenceDays">Days marked with an excused-absence code.</param>
/// <param name="UnexcusedAbsenceDays">Days marked with an unexcused-absence code.</param>
/// <param name="RecordedDays">Total days that have any attendance record (present or absent).</param>
public readonly record struct AbsenceTally(int ExcusedAbsenceDays, int UnexcusedAbsenceDays, int RecordedDays)
{
    public static readonly AbsenceTally Empty = new(0, 0, 0);

    /// <summary>All absence days, excused or not — the measure the legacy threshold used.</summary>
    public int TotalAbsenceDays => ExcusedAbsenceDays + UnexcusedAbsenceDays;
}
