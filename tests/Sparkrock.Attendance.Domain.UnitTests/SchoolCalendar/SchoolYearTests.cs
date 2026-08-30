using System.Globalization;
using Sparkrock.Attendance.Domain.Common;
using Sparkrock.Attendance.Domain.SchoolCalendar;

namespace Sparkrock.Attendance.Domain.UnitTests.SchoolCalendar;

public sealed class SchoolYearTests
{
    [Theory]
    [InlineData("2026-08-31", "2025-2026")] // day before the September rollover
    [InlineData("2026-09-01", "2026-2027")] // rollover day
    [InlineData("2027-01-15", "2026-2027")]
    [InlineData("2026-12-31", "2026-2027")]
    public void Containing_uses_the_september_boundary_by_default(string date, string expectedLabel)
    {
        var schoolYear = SchoolYear.Containing(DateOnly.Parse(date, CultureInfo.InvariantCulture));

        schoolYear.Label.ShouldBe(expectedLabel);
    }

    [Fact]
    public void Containing_honours_a_custom_start_month()
    {
        var august = SchoolYear.Containing(new DateOnly(2026, 8, 15), startMonth: 8);

        august.Label.ShouldBe("2026-2027");
        august.StartDate.ShouldBe(new DateOnly(2026, 8, 1));
        august.EndDate.ShouldBe(new DateOnly(2027, 7, 31));
    }

    [Fact]
    public void FromStartYear_produces_an_inclusive_range()
    {
        var year = SchoolYear.FromStartYear(2025);

        year.StartDate.ShouldBe(new DateOnly(2025, 9, 1));
        year.EndDate.ShouldBe(new DateOnly(2026, 8, 31));
        year.Contains(new DateOnly(2025, 9, 1)).ShouldBeTrue();
        year.Contains(new DateOnly(2026, 8, 31)).ShouldBeTrue();
        year.Contains(new DateOnly(2026, 9, 1)).ShouldBeFalse();
    }

    [Theory]
    [InlineData("2025-2026", 2025)]
    [InlineData("1999-2000", 1999)]
    public void Parse_accepts_canonical_labels(string label, int expectedStartYear)
        => SchoolYear.Parse(label).StartYear.ShouldBe(expectedStartYear);

    [Theory]
    [InlineData("2025")]
    [InlineData("2025-2027")]
    [InlineData("2026-2025")]
    [InlineData("not-a-year")]
    [InlineData("")]
    public void Parse_rejects_malformed_labels(string label)
        => Should.Throw<DomainException>(() => SchoolYear.Parse(label));

    [Fact]
    public void TryParse_returns_false_for_bad_input()
        => SchoolYear.TryParse("2026-2028", out _).ShouldBeFalse();
}
