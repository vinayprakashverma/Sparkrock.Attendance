using Sparkrock.Attendance.Domain.ChronicAbsence;
using Sparkrock.Attendance.Domain.Common;
using Sparkrock.Attendance.Domain.SchoolCalendar;

namespace Sparkrock.Attendance.Domain.Schools;

/// <summary>
/// A school. Owns the two policy knobs the attendance rules depend on:
/// the academic-year rollover month and the chronic-absence threshold.
/// </summary>
public sealed class School : Entity
{
    private School()
    {
    }

    private School(Guid id, string name, int schoolYearStartMonth, int chronicAbsenceDayThreshold, bool isActive)
        : base(id)
    {
        Name = Guard.AgainstNullOrWhiteSpace(name, "school.name_required");
        SchoolYearStartMonth = Guard.AgainstOutOfRange(schoolYearStartMonth, 1, 12, "school.invalid_start_month");
        ChronicAbsenceDayThreshold = Guard.AgainstOutOfRange(chronicAbsenceDayThreshold, 1, 365, "school.invalid_threshold");
        IsActive = isActive;
    }

    public string Name { get; private set; } = null!;

    /// <summary>1-12; the month the academic year rolls over (legacy: September).</summary>
    public int SchoolYearStartMonth { get; private set; }

    /// <summary>
    /// Number of absence days in a school year at or above which a student is considered
    /// chronically absent. Legacy default when unconfigured was 10.
    /// </summary>
    public int ChronicAbsenceDayThreshold { get; private set; }

    public bool IsActive { get; private set; }

    public static School Create(
        Guid id,
        string name,
        int schoolYearStartMonth = SchoolYear.DefaultStartMonth,
        int chronicAbsenceDayThreshold = ChronicAbsencePolicy.DefaultAbsenceDayThreshold,
        bool isActive = true)
        => new(id, name, schoolYearStartMonth, chronicAbsenceDayThreshold, isActive);

    public SchoolYear SchoolYearContaining(DateOnly date) => SchoolYear.Containing(date, SchoolYearStartMonth);

    public ChronicAbsencePolicy ChronicAbsencePolicy => new(ChronicAbsenceDayThreshold);
}
