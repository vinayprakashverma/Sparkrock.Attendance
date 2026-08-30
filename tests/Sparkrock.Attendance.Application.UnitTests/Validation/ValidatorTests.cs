using FluentValidation;
using Microsoft.Extensions.Options;
using Sparkrock.Attendance.Application.Attendance.GetAttendanceHistory;
using Sparkrock.Attendance.Application.Attendance.GetChronicAbsenceStatus;
using Sparkrock.Attendance.Application.Attendance.SaveDailyAttendance;
using Sparkrock.Attendance.Application.Common;
using Sparkrock.Attendance.Application.UnitTests.TestSupport;

namespace Sparkrock.Attendance.Application.UnitTests.Validation;

public sealed class ValidatorTests
{
    private static readonly IOptions<AttendanceOptions> Options =
        Microsoft.Extensions.Options.Options.Create(new AttendanceOptions());

    private static readonly FakeDateTimeProvider Clock = new(new DateOnly(2026, 2, 10));

    private static SaveDailyAttendanceCommand SaveCommand(DateOnly date, params SaveDailyAttendanceEntry[] entries) => new()
    {
        SchoolId = Guid.NewGuid(),
        Date = date,
        Entries = entries,
    };

    private static SaveDailyAttendanceEntry Entry(string code = "P", int minutesLate = 0, Guid? studentId = null)
        => new() { StudentId = studentId ?? Guid.NewGuid(), Code = code, MinutesLate = minutesLate };

    private static SaveDailyAttendanceValidator SaveValidator() => new(Clock, Options);

    [Fact]
    public async Task Save_rejects_a_future_date()
    {
        var result = await SaveValidator().ValidateAsync(SaveCommand(new DateOnly(2026, 2, 11), Entry()));
        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == "Date");
    }

    [Fact]
    public async Task Save_rejects_a_date_older_than_the_backdate_window()
    {
        var result = await SaveValidator().ValidateAsync(SaveCommand(new DateOnly(2025, 12, 1), Entry()));
        result.IsValid.ShouldBeFalse();
    }

    [Fact]
    public async Task Save_rejects_an_empty_batch()
    {
        var result = await SaveValidator().ValidateAsync(SaveCommand(new DateOnly(2026, 2, 10)));
        result.IsValid.ShouldBeFalse();
    }

    [Fact]
    public async Task Save_rejects_a_duplicated_student()
    {
        var studentId = Guid.NewGuid();
        var result = await SaveValidator().ValidateAsync(
            SaveCommand(new DateOnly(2026, 2, 10), Entry(studentId: studentId), Entry(studentId: studentId)));
        result.IsValid.ShouldBeFalse();
    }

    [Fact]
    public async Task Save_rejects_a_missing_code()
    {
        var result = await SaveValidator().ValidateAsync(SaveCommand(new DateOnly(2026, 2, 10), Entry(code: "")));
        result.IsValid.ShouldBeFalse();
    }

    [Fact]
    public async Task Save_accepts_a_well_formed_command()
    {
        var result = await SaveValidator().ValidateAsync(SaveCommand(new DateOnly(2026, 2, 10), Entry()));
        result.IsValid.ShouldBeTrue();
    }

    [Theory]
    [InlineData("2025-26")]
    [InlineData("25-2026")]
    [InlineData("abcd-efgh")]
    public async Task History_rejects_a_malformed_school_year(string schoolYear)
    {
        var result = await new GetAttendanceHistoryValidator(Options)
            .ValidateAsync(new GetAttendanceHistoryQuery { StudentId = Guid.NewGuid(), SchoolYear = schoolYear });
        result.IsValid.ShouldBeFalse();
    }

    [Fact]
    public async Task History_rejects_supplying_both_a_school_year_and_a_range()
    {
        var result = await new GetAttendanceHistoryValidator(Options).ValidateAsync(new GetAttendanceHistoryQuery
        {
            StudentId = Guid.NewGuid(),
            SchoolYear = "2025-2026",
            From = new DateOnly(2025, 9, 1),
            To = new DateOnly(2025, 9, 30),
        });
        result.IsValid.ShouldBeFalse();
    }

    [Fact]
    public async Task History_rejects_an_inverted_range()
    {
        var result = await new GetAttendanceHistoryValidator(Options).ValidateAsync(new GetAttendanceHistoryQuery
        {
            StudentId = Guid.NewGuid(),
            From = new DateOnly(2026, 2, 1),
            To = new DateOnly(2026, 1, 1),
        });
        result.IsValid.ShouldBeFalse();
    }

    [Fact]
    public async Task Chronic_status_rejects_a_malformed_school_year()
    {
        var result = await new GetChronicAbsenceStatusValidator()
            .ValidateAsync(new GetChronicAbsenceStatusQuery { StudentId = Guid.NewGuid(), SchoolYear = "twenty-twenty" });
        result.IsValid.ShouldBeFalse();
    }
}
