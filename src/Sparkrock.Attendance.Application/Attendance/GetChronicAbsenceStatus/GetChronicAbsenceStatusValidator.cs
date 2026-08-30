using FluentValidation;
using Sparkrock.Attendance.Application.Common;

namespace Sparkrock.Attendance.Application.Attendance.GetChronicAbsenceStatus;

public sealed class GetChronicAbsenceStatusValidator : AbstractValidator<GetChronicAbsenceStatusQuery>
{
    public GetChronicAbsenceStatusValidator()
    {
        RuleFor(q => q.StudentId).NotEmpty();

        RuleFor(q => q.SchoolYear)
            .Matches(SchoolYearPattern.Regex).When(q => !string.IsNullOrWhiteSpace(q.SchoolYear))
            .WithMessage("School year must be in the form 'YYYY-YYYY'.");
    }
}
