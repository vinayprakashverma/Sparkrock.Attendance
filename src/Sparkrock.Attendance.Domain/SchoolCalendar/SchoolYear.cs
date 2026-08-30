using System.Globalization;
using Sparkrock.Attendance.Domain.Common;

namespace Sparkrock.Attendance.Domain.SchoolCalendar;

/// <summary>
/// A single academic year, identified by the calendar year in which it starts
/// (e.g. <c>2025-2026</c>). The month on which a year rolls over is configurable per school
/// (legacy hard-coded September). This value object is the single source of truth for that
/// rule; the legacy code re-derived it inline in every query and stored proc.
/// </summary>
public readonly record struct SchoolYear
{
    public const int DefaultStartMonth = 9; // September, matching legacy behaviour.

    private SchoolYear(int startYear, int startMonth, DateOnly startDate, DateOnly endDate)
    {
        StartYear = startYear;
        StartMonth = startMonth;
        StartDate = startDate;
        EndDate = endDate;
    }

    /// <summary>Calendar year the academic year begins in.</summary>
    public int StartYear { get; }

    /// <summary>Calendar year the academic year ends in.</summary>
    public int EndYear => StartYear + 1;

    /// <summary>1-12 month the academic year rolls over on.</summary>
    public int StartMonth { get; }

    /// <summary>First day of the academic year (inclusive).</summary>
    public DateOnly StartDate { get; }

    /// <summary>Last day of the academic year (inclusive).</summary>
    public DateOnly EndDate { get; }

    /// <summary>Canonical label, e.g. <c>2025-2026</c>.</summary>
    public string Label => $"{StartYear:D4}-{EndYear:D4}";

    /// <summary>The academic year that contains <paramref name="date"/>.</summary>
    public static SchoolYear Containing(DateOnly date, int startMonth = DefaultStartMonth)
    {
        ValidateStartMonth(startMonth);

        var startYear = date.Month >= startMonth ? date.Year : date.Year - 1;
        return FromStartYear(startYear, startMonth);
    }

    /// <summary>Builds the academic year beginning in <paramref name="startYear"/>.</summary>
    public static SchoolYear FromStartYear(int startYear, int startMonth = DefaultStartMonth)
    {
        ValidateStartMonth(startMonth);
        if (startYear is < 1900 or > 2999)
        {
            throw new DomainException("school_year.out_of_range", "School year is outside the supported range.");
        }

        var start = new DateOnly(startYear, startMonth, 1);
        var end = start.AddYears(1).AddDays(-1);
        return new SchoolYear(startYear, startMonth, start, end);
    }

    /// <summary>Parses a canonical <c>YYYY-YYYY</c> label.</summary>
    public static SchoolYear Parse(string label, int startMonth = DefaultStartMonth)
    {
        if (!TryParse(label, out var year, startMonth))
        {
            throw new DomainException("school_year.invalid_format", $"'{label}' is not a valid school year (expected 'YYYY-YYYY').");
        }

        return year;
    }

    public static bool TryParse(string? label, out SchoolYear year, int startMonth = DefaultStartMonth)
    {
        year = default;
        if (string.IsNullOrWhiteSpace(label))
        {
            return false;
        }

        var parts = label.Trim().Split('-');
        if (parts.Length != 2
            || !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var first)
            || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var second)
            || second != first + 1)
        {
            return false;
        }

        try
        {
            year = FromStartYear(first, startMonth);
            return true;
        }
        catch (DomainException)
        {
            return false;
        }
    }

    public bool Contains(DateOnly date) => date >= StartDate && date <= EndDate;

    public override string ToString() => Label;

    private static void ValidateStartMonth(int startMonth)
    {
        if (startMonth is < 1 or > 12)
        {
            throw new DomainException("school_year.invalid_start_month", "School year start month must be between 1 and 12.");
        }
    }
}
