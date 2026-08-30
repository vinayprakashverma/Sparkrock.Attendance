using Sparkrock.Attendance.Domain.Common;

namespace Sparkrock.Attendance.Domain.Attendance;

/// <summary>
/// Configurable reference data describing one attendance marking (e.g. <c>P</c> = Present,
/// <c>A</c> = Unexcused absence, <c>E</c> = Excused absence, <c>T</c> = Tardy).
/// The legacy system looked codes up by this short string and silently treated an unknown
/// code as "present"; the new design rejects unknown or inactive codes instead.
/// </summary>
public sealed class AttendanceCode : Entity
{
    public const int MaxCodeLength = 8;

    private AttendanceCode()
    {
    }

    private AttendanceCode(Guid id, string code, string description, bool isAbsence, bool isExcused, bool isActive)
        : base(id)
    {
        Code = Guard.AgainstTooLong(
            Guard.AgainstNullOrWhiteSpace(code, "attendance_code.code_required").ToUpperInvariant(),
            MaxCodeLength,
            "attendance_code.code_too_long");
        Description = Guard.AgainstNullOrWhiteSpace(description, "attendance_code.description_required");
        IsAbsence = isAbsence;
        IsExcused = isExcused && isAbsence; // "excused" is only meaningful for an absence.
        IsActive = isActive;
    }

    /// <summary>Short natural key, upper-cased (e.g. <c>A</c>).</summary>
    public string Code { get; private set; } = null!;

    public string Description { get; private set; } = null!;

    public bool IsAbsence { get; private set; }

    public bool IsExcused { get; private set; }

    public bool IsActive { get; private set; }

    public AttendanceClassification Classification => new(IsAbsence, IsExcused);

    public static AttendanceCode Create(Guid id, string code, string description, bool isAbsence, bool isExcused, bool isActive = true)
        => new(id, code, description, isAbsence, isExcused, isActive);
}
