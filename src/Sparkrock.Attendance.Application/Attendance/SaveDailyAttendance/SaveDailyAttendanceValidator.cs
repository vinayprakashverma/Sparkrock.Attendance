using FluentValidation;
using Microsoft.Extensions.Options;
using Sparkrock.Attendance.Application.Abstractions;
using Sparkrock.Attendance.Application.Common;
using Sparkrock.Attendance.Domain.Attendance;

namespace Sparkrock.Attendance.Application.Attendance.SaveDailyAttendance;

/// <summary>Structural validation only — existence and cross-entity rules live in the handler.</summary>
public sealed class SaveDailyAttendanceValidator : AbstractValidator<SaveDailyAttendanceCommand>
{
    public SaveDailyAttendanceValidator(IDateTimeProvider clock, IOptions<AttendanceOptions> options)
    {
        var opt = options.Value;

        RuleFor(c => c.SchoolId).NotEmpty();

        RuleFor(c => c.Date)
            .Must(d => d != default).WithMessage("Date is required.")
            .Must(d => opt.AllowFutureDates || d <= clock.Today)
                .WithMessage("Attendance cannot be recorded for a future date.")
            .Must(d => d >= clock.Today.AddDays(-opt.MaxBackdateDays))
                .WithMessage($"Attendance cannot be back-dated more than {opt.MaxBackdateDays} days.");

        RuleFor(c => c.Entries)
            .NotEmpty().WithMessage("At least one attendance entry is required.")
            .Must(e => e.Count <= opt.MaxEntriesPerRequest)
                .WithMessage($"A request may contain at most {opt.MaxEntriesPerRequest} entries.")
            .Must(e => e.Select(x => x.StudentId).Distinct().Count() == e.Count)
                .WithMessage("A student may appear at most once per request.");

        RuleForEach(c => c.Entries).ChildRules(entry =>
        {
            entry.RuleFor(e => e.StudentId).NotEmpty();

            entry.RuleFor(e => e.Code)
                .NotEmpty().WithMessage("An attendance code is required for every student.")
                .MaximumLength(AttendanceCode.MaxCodeLength);

            entry.RuleFor(e => e.MinutesLate)
                .InclusiveBetween(0, AttendanceRecord.MaxMinutesLate);

            entry.RuleFor(e => e.Note)
                .MaximumLength(AttendanceRecord.MaxNoteLength);
        });
    }
}
