using System.ComponentModel.DataAnnotations;

namespace Sparkrock.Attendance.Application.Common;

/// <summary>
/// Tunables for the attendance use cases. Bound from the <c>Attendance</c> configuration section.
/// Defaults encode the recommended assumptions from the legacy analysis (see docs/legacy-analysis.md).
/// </summary>
public sealed class AttendanceOptions
{
    public const string SectionName = "Attendance";

    /// <summary>Reject attendance dates more than this many days before "today". Assumption: 30.</summary>
    [Range(0, 3650)]
    public int MaxBackdateDays { get; set; } = 30;

    /// <summary>Reject attendance dates in the future. Assumption: not allowed.</summary>
    public bool AllowFutureDates { get; set; }

    /// <summary>Upper bound on students per save request (payload-size / abuse guard).</summary>
    [Range(1, 5000)]
    public int MaxEntriesPerRequest { get; set; } = 500;

    /// <summary>Upper bound on the span of an explicit history date-range query.</summary>
    [Range(1, 3660)]
    public int MaxHistoryRangeDays { get; set; } = 400;

    /// <summary>IANA/Windows time-zone id used to evaluate "today". Empty = server local time.</summary>
    public string OperatingTimeZone { get; set; } = string.Empty;
}
