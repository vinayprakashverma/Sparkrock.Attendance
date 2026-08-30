namespace Sparkrock.Attendance.Application.Common;

internal static class SchoolYearPattern
{
    /// <summary>Structural check only (<c>YYYY-YYYY</c>); the year-ordering rule is enforced on parse.</summary>
    public const string Regex = @"^\d{4}-\d{4}$";
}
