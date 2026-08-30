using Sparkrock.Attendance.Domain.Attendance;
using Sparkrock.Attendance.Domain.Common;
using Sparkrock.Attendance.Domain.Schools;

namespace Sparkrock.Attendance.Domain.UnitTests.Attendance;

public sealed class AttendanceCodeAndSchoolTests
{
    [Fact]
    public void Attendance_code_value_is_upper_cased()
        => AttendanceCode.Create(Guid.NewGuid(), "iss", "In-school suspension", isAbsence: false, isExcused: false)
            .Code.ShouldBe("ISS");

    [Fact]
    public void Excused_is_only_meaningful_for_an_absence()
        => AttendanceCode.Create(Guid.NewGuid(), "T", "Tardy", isAbsence: false, isExcused: true)
            .IsExcused.ShouldBeFalse();

    [Fact]
    public void School_defaults_match_the_legacy_behaviour()
    {
        var school = School.Create(Guid.NewGuid(), "Test School");

        school.SchoolYearStartMonth.ShouldBe(9);
        school.ChronicAbsenceDayThreshold.ShouldBe(10);
        school.IsActive.ShouldBeTrue();
    }

    [Fact]
    public void School_year_resolution_uses_the_school_start_month()
    {
        var school = School.Create(Guid.NewGuid(), "Term-3 School", schoolYearStartMonth: 7);

        school.SchoolYearContaining(new DateOnly(2026, 7, 1)).Label.ShouldBe("2026-2027");
        school.SchoolYearContaining(new DateOnly(2026, 6, 30)).Label.ShouldBe("2025-2026");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(13)]
    public void School_rejects_an_invalid_start_month(int month)
        => Should.Throw<DomainException>(() => School.Create(Guid.NewGuid(), "X", schoolYearStartMonth: month));

    [Fact]
    public void School_rejects_a_non_positive_threshold()
        => Should.Throw<DomainException>(() => School.Create(Guid.NewGuid(), "X", chronicAbsenceDayThreshold: 0));
}
