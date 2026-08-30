using FluentValidation;
using Microsoft.Extensions.Options;
using Sparkrock.Attendance.Application.Common;

namespace Sparkrock.Attendance.Application.Attendance.GetAttendanceHistory;

public sealed class GetAttendanceHistoryValidator : AbstractValidator<GetAttendanceHistoryQuery>
{
    public GetAttendanceHistoryValidator(IOptions<AttendanceOptions> options)
    {
        var maxRange = options.Value.MaxHistoryRangeDays;

        RuleFor(q => q.StudentId).NotEmpty();

        RuleFor(q => q.SchoolYear)
            .Matches(SchoolYearPattern.Regex).When(q => !string.IsNullOrWhiteSpace(q.SchoolYear))
            .WithMessage("School year must be in the form 'YYYY-YYYY'.");

        When(q => q.From is not null || q.To is not null, () =>
        {
            RuleFor(q => q.From).NotNull().WithMessage("'from' is required when 'to' is supplied.");
            RuleFor(q => q.To).NotNull().WithMessage("'to' is required when 'from' is supplied.");

            RuleFor(q => q)
                .Must(q => q.From is null || q.To is null || q.From <= q.To)
                    .WithMessage("'from' must be on or before 'to'.")
                .Must(q => q.From is null || q.To is null || q.To.Value.DayNumber - q.From.Value.DayNumber + 1 <= maxRange)
                    .WithMessage($"The requested range exceeds the maximum of {maxRange} days.")
                .Must(q => string.IsNullOrWhiteSpace(q.SchoolYear))
                    .WithMessage("Supply either a school year or an explicit date range, not both.");
        });
    }
}
