using Sparkrock.Attendance.Application.Abstractions;
using Sparkrock.Attendance.Application.Abstractions.Messaging;
using Sparkrock.Attendance.Application.Abstractions.Persistence;
using Sparkrock.Attendance.Application.Common;
using Sparkrock.Attendance.Application.Common.Exceptions;
using Sparkrock.Attendance.Domain.ChronicAbsence;

namespace Sparkrock.Attendance.Application.Attendance.GetChronicAbsenceStatus;

internal sealed class GetChronicAbsenceStatusHandler(
    IStudentRepository students,
    ISchoolRepository schools,
    IAttendanceRecordRepository attendanceRecords,
    IChronicAbsenceCalculator calculator,
    ICurrentUser currentUser,
    IDateTimeProvider clock)
    : IRequestHandler<GetChronicAbsenceStatusQuery, ChronicAbsenceStatusResponse>
{
    public async Task<ChronicAbsenceStatusResponse> Handle(GetChronicAbsenceStatusQuery request, CancellationToken cancellationToken)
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

        var tally = await attendanceRecords
            .GetAbsenceTallyAsync(request.StudentId, schoolYear.StartDate, schoolYear.EndDate, cancellationToken)
            .ConfigureAwait(false);

        var assessment = calculator.Assess(tally, school.ChronicAbsencePolicy, schoolYear);

        return new ChronicAbsenceStatusResponse
        {
            StudentId = request.StudentId,
            SchoolYear = assessment.SchoolYear.Label,
            IsChronicallyAbsent = assessment.IsChronicallyAbsent,
            AbsenceDays = assessment.AbsenceDays,
            ExcusedAbsenceDays = assessment.ExcusedAbsenceDays,
            UnexcusedAbsenceDays = assessment.UnexcusedAbsenceDays,
            RecordedDays = assessment.RecordedDays,
            ThresholdDays = assessment.ThresholdDays,
            DaysUntilChronic = assessment.DaysUntilChronic,
            AbsenceRate = assessment.AbsenceRate,
        };
    }
}
