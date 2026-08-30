using Sparkrock.Attendance.Domain.Attendance;
using Sparkrock.Attendance.Domain.Common;

namespace Sparkrock.Attendance.Domain.UnitTests.Attendance;

public sealed class AttendanceRecordTests
{
    private static readonly Guid StudentId = Guid.NewGuid();
    private static readonly Guid SchoolId = Guid.NewGuid();
    private static readonly DateOnly Date = new(2026, 2, 10);

    private static AttendanceCode Code(string code = "A", bool isAbsence = true, bool isExcused = false, bool isActive = true)
        => AttendanceCode.Create(Guid.NewGuid(), code, $"{code} description", isAbsence, isExcused, isActive);

    private static AttendanceRecord NewRecord(AttendanceCode code, int minutesLate = 0, string? note = null)
        => AttendanceRecord.Create(Guid.NewGuid(), StudentId, SchoolId, Date, code, minutesLate, note, "teacher@school", DateTimeOffset.UtcNow);

    [Fact]
    public void Create_snapshots_the_code_semantics()
    {
        var record = NewRecord(Code("E", isAbsence: true, isExcused: true));

        record.IsAbsence.ShouldBeTrue();
        record.IsExcused.ShouldBeTrue();
        record.CodeValue.ShouldBe("E");
        record.Classification.ShouldBe(new AttendanceClassification(true, true));
        record.ConcurrencyToken.ShouldNotBe(Guid.Empty);
    }

    [Fact]
    public void Amend_rotates_the_concurrency_token_and_records_the_modifier()
    {
        var record = NewRecord(Code("A"));
        var original = record.ConcurrencyToken;

        record.Amend(Code("P", isAbsence: false), minutesLate: 0, note: "corrected", "principal@school", DateTimeOffset.UtcNow);

        record.ConcurrencyToken.ShouldNotBe(original);
        record.IsAbsence.ShouldBeFalse();
        record.CodeValue.ShouldBe("P");
        record.LastModifiedBy.ShouldBe("principal@school");
        record.LastModifiedAtUtc.ShouldNotBeNull();
    }

    [Fact]
    public void Minutes_late_cannot_be_recorded_against_an_absence()
        => Should.Throw<DomainException>(() => NewRecord(Code("A", isAbsence: true), minutesLate: 20))
            .Code.ShouldBe("attendance.late_with_absence");

    [Fact]
    public void Minutes_late_is_allowed_with_a_present_code()
        => NewRecord(Code("T", isAbsence: false), minutesLate: 15).MinutesLate.ShouldBe(15);

    [Fact]
    public void Note_longer_than_the_limit_is_rejected()
        => Should.Throw<DomainException>(() => NewRecord(Code("P", isAbsence: false), note: new string('x', 501)))
            .Code.ShouldBe("attendance.note_too_long");

    [Fact]
    public void An_inactive_code_cannot_be_applied()
        => Should.Throw<DomainException>(() => NewRecord(Code("A", isActive: false)))
            .Code.ShouldBe("attendance.code_inactive");

    [Fact]
    public void Negative_minutes_late_is_rejected()
        => Should.Throw<DomainException>(() => NewRecord(Code("P", isAbsence: false), minutesLate: -1));
}
