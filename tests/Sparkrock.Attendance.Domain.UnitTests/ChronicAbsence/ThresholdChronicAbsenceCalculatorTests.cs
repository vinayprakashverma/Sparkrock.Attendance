using Sparkrock.Attendance.Domain.ChronicAbsence;
using Sparkrock.Attendance.Domain.SchoolCalendar;

namespace Sparkrock.Attendance.Domain.UnitTests.ChronicAbsence;

public sealed class ThresholdChronicAbsenceCalculatorTests
{
    private readonly ThresholdChronicAbsenceCalculator _calculator = new();
    private readonly SchoolYear _year = SchoolYear.FromStartYear(2025);

    [Theory]
    [InlineData(9, false)]
    [InlineData(10, true)]  // legacy rule is ">=", so exactly the threshold counts
    [InlineData(15, true)]
    public void Chronic_when_total_absence_days_reach_the_threshold(int absenceDays, bool expected)
    {
        var tally = new AbsenceTally(ExcusedAbsenceDays: 0, UnexcusedAbsenceDays: absenceDays, RecordedDays: 180);

        var assessment = _calculator.Assess(tally, new ChronicAbsencePolicy(10), _year);

        assessment.IsChronicallyAbsent.ShouldBe(expected);
        assessment.AbsenceDays.ShouldBe(absenceDays);
    }

    [Fact]
    public void Excused_and_unexcused_absences_both_count_toward_the_total()
    {
        var tally = new AbsenceTally(ExcusedAbsenceDays: 6, UnexcusedAbsenceDays: 4, RecordedDays: 100);

        var assessment = _calculator.Assess(tally, new ChronicAbsencePolicy(10), _year);

        assessment.IsChronicallyAbsent.ShouldBeTrue();
        assessment.ExcusedAbsenceDays.ShouldBe(6);
        assessment.UnexcusedAbsenceDays.ShouldBe(4);
        assessment.AbsenceDays.ShouldBe(10);
    }

    [Fact]
    public void Reports_days_until_chronic_and_absence_rate()
    {
        var tally = new AbsenceTally(ExcusedAbsenceDays: 1, UnexcusedAbsenceDays: 3, RecordedDays: 40);

        var assessment = _calculator.Assess(tally, new ChronicAbsencePolicy(10), _year);

        assessment.DaysUntilChronic.ShouldBe(6);
        assessment.AbsenceRate.ShouldBe(0.1m);
    }

    [Fact]
    public void Absence_rate_is_null_when_no_days_are_recorded()
    {
        var assessment = _calculator.Assess(AbsenceTally.Empty, ChronicAbsencePolicy.Default, _year);

        assessment.AbsenceRate.ShouldBeNull();
        assessment.IsChronicallyAbsent.ShouldBeFalse();
        assessment.DaysUntilChronic.ShouldBe(10);
    }
}
