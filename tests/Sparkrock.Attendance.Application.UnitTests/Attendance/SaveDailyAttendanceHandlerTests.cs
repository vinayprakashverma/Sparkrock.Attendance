using Microsoft.EntityFrameworkCore;
using Sparkrock.Attendance.Application.Attendance.SaveDailyAttendance;
using Sparkrock.Attendance.Application.Common.Exceptions;
using Sparkrock.Attendance.Application.UnitTests.TestSupport;

namespace Sparkrock.Attendance.Application.UnitTests.Attendance;

public sealed class SaveDailyAttendanceHandlerTests
{
    private static SaveDailyAttendanceHandler CreateHandler(AttendanceTestHarness h) => new(
        h.Schools, h.Students, h.Codes, h.Records, h.UnitOfWork, h.CurrentUser, h.Clock,
        AttendanceTestHarness.Logger<SaveDailyAttendanceHandler>());

    private static SaveDailyAttendanceCommand Command(AttendanceTestHarness h, params SaveDailyAttendanceEntry[] entries) => new()
    {
        SchoolId = AttendanceTestHarness.SchoolId,
        Date = h.Clock.Today,
        Entries = entries,
    };

    private static SaveDailyAttendanceEntry Entry(Guid studentId, string code, int minutesLate = 0, string? note = null)
        => new() { StudentId = studentId, Code = code, MinutesLate = minutesLate, Note = note };

    [Fact]
    public async Task Creates_records_for_each_student()
    {
        await using var h = await AttendanceTestHarness.CreateAsync();
        var handler = CreateHandler(h);

        var result = await handler.Handle(
            Command(h, Entry(AttendanceTestHarness.AdaId, "P"), Entry(AttendanceTestHarness.AlanId, "A")),
            CancellationToken.None);

        result.Created.ShouldBe(2);
        result.Updated.ShouldBe(0);
        (await h.Db.AttendanceRecords.CountAsync()).ShouldBe(2);
    }

    [Fact]
    public async Task Resubmitting_a_day_amends_in_place_rather_than_duplicating()
    {
        await using var h = await AttendanceTestHarness.CreateAsync();
        var handler = CreateHandler(h);

        await handler.Handle(Command(h, Entry(AttendanceTestHarness.AdaId, "A")), CancellationToken.None);
        var result = await handler.Handle(Command(h, Entry(AttendanceTestHarness.AdaId, "E")), CancellationToken.None);

        result.Created.ShouldBe(0);
        result.Updated.ShouldBe(1);

        var records = await h.Db.AttendanceRecords.AsNoTracking().Where(r => r.StudentId == AttendanceTestHarness.AdaId).ToListAsync();
        records.Count.ShouldBe(1);
        records[0].CodeValue.ShouldBe("E");
        records[0].IsExcused.ShouldBeTrue();
        records[0].LastModifiedAtUtc.ShouldNotBeNull();
    }

    [Fact]
    public async Task Rejects_the_whole_batch_when_any_code_is_unknown()
    {
        await using var h = await AttendanceTestHarness.CreateAsync();
        var handler = CreateHandler(h);

        var ex = await Should.ThrowAsync<ValidationException>(() => handler.Handle(
            Command(h, Entry(AttendanceTestHarness.AdaId, "P"), Entry(AttendanceTestHarness.AlanId, "ZZZ")),
            CancellationToken.None));

        ex.Errors.Keys.ShouldContain("Entries[1].Code");
        (await h.Db.AttendanceRecords.CountAsync()).ShouldBe(0); // atomic: nothing written
    }

    [Fact]
    public async Task Rejects_a_student_from_another_school()
    {
        await using var h = await AttendanceTestHarness.CreateAsync();
        var handler = CreateHandler(h);

        var ex = await Should.ThrowAsync<ValidationException>(() => handler.Handle(
            Command(h, Entry(AttendanceTestHarness.OtherSchoolStudentId, "P")),
            CancellationToken.None));

        ex.Errors.Keys.ShouldContain("Entries[0].StudentId");
    }

    [Fact]
    public async Task Rejects_an_inactive_student()
    {
        await using var h = await AttendanceTestHarness.CreateAsync();
        var handler = CreateHandler(h);

        await Should.ThrowAsync<ValidationException>(() => handler.Handle(
            Command(h, Entry(AttendanceTestHarness.InactiveId, "P")), CancellationToken.None));
    }

    [Fact]
    public async Task Denies_a_caller_not_scoped_to_the_school()
    {
        await using var h = await AttendanceTestHarness.CreateAsync();
        h.CurrentUser.Schools.Clear();
        var handler = CreateHandler(h);

        await Should.ThrowAsync<ForbiddenAccessException>(() => handler.Handle(
            Command(h, Entry(AttendanceTestHarness.AdaId, "P")), CancellationToken.None));
    }

    [Fact]
    public async Task Surfaces_a_domain_rule_as_a_business_rule_error()
    {
        await using var h = await AttendanceTestHarness.CreateAsync();
        var handler = CreateHandler(h);

        // "A" is an absence code; minutes-late against an absence is a domain violation.
        var ex = await Should.ThrowAsync<BusinessRuleException>(() => handler.Handle(
            Command(h, Entry(AttendanceTestHarness.AdaId, "A", minutesLate: 30)), CancellationToken.None));

        ex.Code.ShouldBe("attendance.late_with_absence");
    }
}
