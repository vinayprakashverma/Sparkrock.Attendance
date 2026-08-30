using Sparkrock.Attendance.Application.Attendance.GetChronicAbsenceStatus;
using Sparkrock.Attendance.Application.UnitTests.TestSupport;

namespace Sparkrock.Attendance.Application.UnitTests.Attendance;

public sealed class GetChronicAbsenceStatusHandlerTests
{
    private static GetChronicAbsenceStatusHandler CreateHandler(AttendanceTestHarness h) => new(
        h.Students, h.Schools, h.Records, h.Calculator, h.CurrentUser, h.Clock);

    private static (DateOnly, string)[] AbsenceDays(int count)
        => Enumerable.Range(0, count).Select(i => (new DateOnly(2025, 10, 1).AddDays(i), "A")).ToArray();

    [Fact]
    public async Task Not_chronic_below_the_threshold()
    {
        await using var h = await AttendanceTestHarness.CreateAsync(today: new DateOnly(2026, 3, 1), chronicThreshold: 10);
        await h.GivenAttendanceAsync(AttendanceTestHarness.AdaId, AbsenceDays(9));

        var response = await CreateHandler(h).Handle(
            new GetChronicAbsenceStatusQuery { StudentId = AttendanceTestHarness.AdaId }, CancellationToken.None);

        response.IsChronicallyAbsent.ShouldBeFalse();
        response.AbsenceDays.ShouldBe(9);
        response.DaysUntilChronic.ShouldBe(1);
        response.ThresholdDays.ShouldBe(10);
        response.SchoolYear.ShouldBe("2025-2026");
    }

    [Fact]
    public async Task Chronic_once_the_threshold_is_reached()
    {
        await using var h = await AttendanceTestHarness.CreateAsync(today: new DateOnly(2026, 3, 1), chronicThreshold: 10);
        await h.GivenAttendanceAsync(AttendanceTestHarness.AdaId, AbsenceDays(10));

        var response = await CreateHandler(h).Handle(
            new GetChronicAbsenceStatusQuery { StudentId = AttendanceTestHarness.AdaId }, CancellationToken.None);

        response.IsChronicallyAbsent.ShouldBeTrue();
        response.DaysUntilChronic.ShouldBe(0);
    }

    [Fact]
    public async Task Uses_the_school_specific_threshold()
    {
        await using var h = await AttendanceTestHarness.CreateAsync(today: new DateOnly(2026, 3, 1), chronicThreshold: 5);
        await h.GivenAttendanceAsync(AttendanceTestHarness.AdaId, AbsenceDays(5));

        var response = await CreateHandler(h).Handle(
            new GetChronicAbsenceStatusQuery { StudentId = AttendanceTestHarness.AdaId }, CancellationToken.None);

        response.IsChronicallyAbsent.ShouldBeTrue();
        response.ThresholdDays.ShouldBe(5);
    }
}
