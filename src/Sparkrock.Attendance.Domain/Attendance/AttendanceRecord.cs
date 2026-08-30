using Sparkrock.Attendance.Domain.Common;

namespace Sparkrock.Attendance.Domain.Attendance;

/// <summary>
/// The authoritative attendance marking for one student on one calendar day — the aggregate
/// root of the write model. Exactly one record may exist per (student, date); resubmitting a
/// day <see cref="Amend">amends</see> the existing record rather than inserting a duplicate.
/// </summary>
public sealed class AttendanceRecord : Entity
{
    public const int MaxNoteLength = 500;
    public const int MaxMinutesLate = 1440;

    private AttendanceRecord()
    {
    }

    private AttendanceRecord(
        Guid id,
        Guid studentId,
        Guid schoolId,
        DateOnly date,
        AttendanceCode code,
        int minutesLate,
        string? note,
        string recordedBy,
        DateTimeOffset recordedAtUtc)
        : base(id)
    {
        StudentId = Guard.AgainstEmpty(studentId, "attendance.student_required");
        SchoolId = Guard.AgainstEmpty(schoolId, "attendance.school_required");
        Date = date;
        RecordedBy = Guard.AgainstNullOrWhiteSpace(recordedBy, "attendance.recorded_by_required");
        RecordedAtUtc = recordedAtUtc;
        ConcurrencyToken = Guid.NewGuid();
        Apply(code, minutesLate, note);
    }

    public Guid StudentId { get; private set; }

    public Guid SchoolId { get; private set; }

    public DateOnly Date { get; private set; }

    /// <summary>Foreign key to the <see cref="AttendanceCode"/> that was applied.</summary>
    public Guid AttendanceCodeId { get; private set; }

    /// <summary>Snapshot of the code's short value at write time (for history display).</summary>
    public string CodeValue { get; private set; } = null!;

    /// <summary>Snapshot: the day was an absence. Captured from the code at write time — see <see cref="AttendanceClassification"/>.</summary>
    public bool IsAbsence { get; private set; }

    /// <summary>Snapshot: the absence was excused. Only meaningful when <see cref="IsAbsence"/> is true.</summary>
    public bool IsExcused { get; private set; }

    /// <summary>The write-time absence semantics as a value object.</summary>
    public AttendanceClassification Classification => new(IsAbsence, IsExcused);

    public int MinutesLate { get; private set; }

    public string? Note { get; private set; }

    public string RecordedBy { get; private set; } = null!;

    public DateTimeOffset RecordedAtUtc { get; private set; }

    public string? LastModifiedBy { get; private set; }

    public DateTimeOffset? LastModifiedAtUtc { get; private set; }

    /// <summary>Provider-agnostic optimistic-concurrency token, rotated on every write.</summary>
    public Guid ConcurrencyToken { get; private set; }

    public static AttendanceRecord Create(
        Guid id,
        Guid studentId,
        Guid schoolId,
        DateOnly date,
        AttendanceCode code,
        int minutesLate,
        string? note,
        string recordedBy,
        DateTimeOffset recordedAtUtc)
        => new(id, studentId, schoolId, date, code, minutesLate, note, recordedBy, recordedAtUtc);

    /// <summary>Replaces the marking for the day (the "update" half of an upsert).</summary>
    public void Amend(AttendanceCode code, int minutesLate, string? note, string modifiedBy, DateTimeOffset modifiedAtUtc)
    {
        Apply(code, minutesLate, note);
        LastModifiedBy = Guard.AgainstNullOrWhiteSpace(modifiedBy, "attendance.modified_by_required");
        LastModifiedAtUtc = modifiedAtUtc;
        ConcurrencyToken = Guid.NewGuid();
    }

    private void Apply(AttendanceCode code, int minutesLate, string? note)
    {
        ArgumentNullException.ThrowIfNull(code);
        if (!code.IsActive)
        {
            throw new DomainException("attendance.code_inactive", $"Attendance code '{code.Code}' is not active.");
        }

        AttendanceCodeId = code.Id;
        CodeValue = code.Code;
        IsAbsence = code.IsAbsence;
        IsExcused = code.IsExcused;
        MinutesLate = Guard.AgainstOutOfRange(minutesLate, 0, MaxMinutesLate, "attendance.minutes_late_out_of_range");

        var trimmed = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (trimmed is not null)
        {
            Guard.AgainstTooLong(trimmed, MaxNoteLength, "attendance.note_too_long");
        }

        Note = trimmed;

        // "Minutes late" only makes sense alongside a present/tardy marking, never a full absence.
        if (IsAbsence && MinutesLate > 0)
        {
            throw new DomainException("attendance.late_with_absence", "Minutes late cannot be recorded for an absence.");
        }
    }
}
