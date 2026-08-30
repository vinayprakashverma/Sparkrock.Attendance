using Sparkrock.Attendance.Application.Abstractions;
using Sparkrock.Attendance.Application.Abstractions.Messaging;
using Sparkrock.Attendance.Application.Abstractions.Persistence;
using Sparkrock.Attendance.Application.Common;
using Sparkrock.Attendance.Application.Common.Exceptions;

namespace Sparkrock.Attendance.Application.Attendance.GetAttendanceHistory;

internal sealed class GetAttendanceHistoryHandler(
    IStudentRepository students,
    ISchoolRepository schools,
    IAttendanceRecordRepository attendanceRecords,
    IAttendanceCodeRepository attendanceCodes,
    ICurrentUser currentUser,
    IDateTimeProvider clock)
    : IRequestHandler<GetAttendanceHistoryQuery, AttendanceHistoryResponse>
{
    public async Task<AttendanceHistoryResponse> Handle(GetAttendanceHistoryQuery request, CancellationToken cancellationToken)
    {
        var student = await students.GetByIdAsync(request.StudentId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException("Student", request.StudentId);

        if (!currentUser.CanAccessSchool(student.SchoolId))
        {
            throw new ForbiddenAccessException("You are not permitted to view attendance for this student.");
        }

        var school = await schools.GetByIdAsync(student.SchoolId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException("School", student.SchoolId);

        var schoolYear = SchoolYearResolver.Resolve(request.SchoolYear, school, clock);

        var (from, to, label) = (request.From, request.To) switch
        {
            ({ } f, { } t) => (f, t, schoolYear.Label),
            _ => (schoolYear.StartDate, schoolYear.EndDate, schoolYear.Label),
        };

        var records = await attendanceRecords.GetHistoryAsync(request.StudentId, from, to, cancellationToken).ConfigureAwait(false);

        var descriptions = (await attendanceCodes.GetAllAsync(cancellationToken).ConfigureAwait(false))
            .GroupBy(c => c.Code, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().Description, StringComparer.OrdinalIgnoreCase);

        var days = records
            .Select(r => new AttendanceHistoryDay
            {
                Date = r.Date,
                Code = r.CodeValue,
                Description = descriptions.GetValueOrDefault(r.CodeValue),
                IsAbsence = r.Classification.IsAbsence,
                IsExcused = r.Classification.IsExcused,
                MinutesLate = r.MinutesLate,
                Note = r.Note,
                RecordedAtUtc = r.RecordedAtUtc,
                LastModifiedAtUtc = r.LastModifiedAtUtc,
            })
            .ToArray();

        return new AttendanceHistoryResponse
        {
            StudentId = request.StudentId,
            SchoolYear = label,
            FromDate = from,
            ToDate = to,
            RecordedDays = days.Length,
            AbsenceDays = days.Count(d => d.IsAbsence),
            ExcusedAbsenceDays = days.Count(d => d is { IsAbsence: true, IsExcused: true }),
            UnexcusedAbsenceDays = days.Count(d => d is { IsAbsence: true, IsExcused: false }),
            LateArrivals = days.Count(d => d.MinutesLate > 0),
            Days = days,
        };
    }
}
