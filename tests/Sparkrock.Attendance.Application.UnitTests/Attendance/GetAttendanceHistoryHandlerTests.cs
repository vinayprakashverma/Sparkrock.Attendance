using Sparkrock.Attendance.Application.Attendance.GetAttendanceHistory;
using Sparkrock.Attendance.Application.Common.Exceptions;
using Sparkrock.Attendance.Application.UnitTests.TestSupport;

namespace Sparkrock.Attendance.Application.UnitTests.Attendance;

public sealed class GetAttendanceHistoryHandlerTests
{
    private static GetAttendanceHistoryHandler CreateHandler(AttendanceTestHarness h) => new(
        h.Students, h.Schools, h.Records, h.Codes, h.CurrentUser, h.Clock);

    [Fact]
    public async Task Returns_the_current_school_year_by_default_most_recent_first()
    {
        await using var h = await AttendanceTestHarness.CreateAsync(today: new DateOnly(2026, 3, 1));
        await h.GivenAttendanceAsync(AttendanceTestHarness.AdaId,
            (new DateOnly(2025, 10, 1), "A"),
            (new DateOnly(2026, 1, 15), "E"),
            (new DateOnly(2026, 2, 20), "P"));

        var response = await CreateHandler(h).Handle(
            new GetAttendanceHistoryQuery { StudentId = AttendanceTestHarness.AdaId }, CancellationToken.None);

        response.SchoolYear.ShouldBe("2025-2026");
        response.Days.Select(d => d.Date).ShouldBe(
        [
            new DateOnly(2026, 2, 20),
            new DateOnly(2026, 1, 15),
            new DateOnly(2025, 10, 1),
        ]);
        response.RecordedDays.ShouldBe(3);
        response.AbsenceDays.ShouldBe(2);
        response.ExcusedAbsenceDays.ShouldBe(1);
        response.UnexcusedAbsenceDays.ShouldBe(1);
        response.Days[0].Description.ShouldBe("Present");
    }

    [Fact]
    public async Task Excludes_records_outside_the_requested_school_year()
    {
        await using var h = await AttendanceTestHarness.CreateAsync(today: new DateOnly(2026, 3, 1));
        await h.GivenAttendanceAsync(AttendanceTestHarness.AdaId,
            (new DateOnly(2024, 11, 1), "A"),   // 2024-2025
            (new DateOnly(2025, 10, 1), "A"));  // 2025-2026

        var response = await CreateHandler(h).Handle(
            new GetAttendanceHistoryQuery { StudentId = AttendanceTestHarness.AdaId, SchoolYear = "2025-2026" },
            CancellationToken.None);

        response.Days.Count.ShouldBe(1);
        response.Days[0].Date.ShouldBe(new DateOnly(2025, 10, 1));
    }

    [Fact]
    public async Task Denies_access_to_a_student_at_another_school()
    {
        await using var h = await AttendanceTestHarness.CreateAsync();

        await Should.ThrowAsync<ForbiddenAccessException>(() => CreateHandler(h).Handle(
            new GetAttendanceHistoryQuery { StudentId = AttendanceTestHarness.OtherSchoolStudentId }, CancellationToken.None));
    }

    [Fact]
    public async Task Unknown_student_is_a_not_found()
    {
        await using var h = await AttendanceTestHarness.CreateAsync();

        await Should.ThrowAsync<NotFoundException>(() => CreateHandler(h).Handle(
            new GetAttendanceHistoryQuery { StudentId = Guid.NewGuid() }, CancellationToken.None));
    }
}
