using Sparkrock.Attendance.Application.Abstractions;
using Sparkrock.Attendance.Application.Common.Exceptions;
using Sparkrock.Attendance.Domain.SchoolCalendar;
using Sparkrock.Attendance.Domain.Schools;

namespace Sparkrock.Attendance.Application.Common;

internal static class SchoolYearResolver
{
    /// <summary>
    /// Resolves a school-year label (already known to be structurally valid) against the school's
    /// configured rollover month, defaulting to the year that contains "today".
    /// </summary>
    public static SchoolYear Resolve(string? label, School school, IDateTimeProvider clock)
    {
        if (string.IsNullOrWhiteSpace(label))
        {
            return school.SchoolYearContaining(clock.Today);
        }

        if (!SchoolYear.TryParse(label, out var schoolYear, school.SchoolYearStartMonth))
        {
            throw new BusinessRuleException("school_year.invalid", $"'{label}' is not a valid school year.");
        }

        return schoolYear;
    }
}
