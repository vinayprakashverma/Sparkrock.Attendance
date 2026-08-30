namespace Sparkrock.Attendance.Domain.Attendance;

/// <summary>
/// The absence semantics of an attendance code, captured on the record at the moment it is
/// written. This is a <em>deliberate</em> snapshot (unlike the legacy schema, which copied the
/// same flags as an accidental side effect): a later edit to a code's meaning must not silently
/// rewrite historical attendance or a student's chronic-absence history.
/// </summary>
/// <param name="IsAbsence">The student was absent for the day.</param>
/// <param name="IsExcused">The absence was excused. Only meaningful when <paramref name="IsAbsence"/> is true.</param>
public readonly record struct AttendanceClassification(bool IsAbsence, bool IsExcused)
{
    public static readonly AttendanceClassification Present = new(false, false);

    public bool IsUnexcusedAbsence => IsAbsence && !IsExcused;

    public bool IsExcusedAbsence => IsAbsence && IsExcused;
}
