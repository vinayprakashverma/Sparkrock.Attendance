using FluentValidation.Results;
using Microsoft.Extensions.Logging;
using Sparkrock.Attendance.Application.Abstractions;
using Sparkrock.Attendance.Application.Abstractions.Messaging;
using Sparkrock.Attendance.Application.Abstractions.Persistence;
using Sparkrock.Attendance.Application.Common.Exceptions;
using Sparkrock.Attendance.Domain.Attendance;
using Sparkrock.Attendance.Domain.Common;
using Sparkrock.Attendance.Domain.Students;

namespace Sparkrock.Attendance.Application.Attendance.SaveDailyAttendance;

internal sealed class SaveDailyAttendanceHandler(
    ISchoolRepository schools,
    IStudentRepository students,
    IAttendanceCodeRepository attendanceCodes,
    IAttendanceRecordRepository attendanceRecords,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IDateTimeProvider clock,
    ILogger<SaveDailyAttendanceHandler> logger)
    : IRequestHandler<SaveDailyAttendanceCommand, SaveDailyAttendanceResult>
{
    private const int MaxConcurrencyRetries = 1;

    public async Task<SaveDailyAttendanceResult> Handle(SaveDailyAttendanceCommand request, CancellationToken cancellationToken)
    {
        var school = await schools.GetByIdAsync(request.SchoolId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException("School", request.SchoolId);

        if (!currentUser.CanAccessSchool(school.Id))
        {
            throw new ForbiddenAccessException("You are not permitted to record attendance for this school.");
        }

        if (!school.IsActive)
        {
            throw new BusinessRuleException("school.inactive", "Attendance cannot be recorded for an inactive school.");
        }

        var studentIds = request.Entries.Select(e => e.StudentId).ToArray();
        var studentsById = (await students.GetByIdsAsync(studentIds, cancellationToken).ConfigureAwait(false))
            .ToDictionary(s => s.Id);

        var codeValues = request.Entries
            .Select(e => e.Code.Trim().ToUpperInvariant())
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        var codesByValue = await attendanceCodes.GetActiveByValuesAsync(codeValues, cancellationToken).ConfigureAwait(false);

        var failures = ValidateEntries(request, school.Id, studentsById, codesByValue);
        if (failures.Count > 0)
        {
            throw new ValidationException(failures);
        }

        var result = await unitOfWork.ExecuteInTransactionAsync(
            ct => PersistAsync(request, studentsById, codesByValue, ct),
            cancellationToken).ConfigureAwait(false);

        logger.LogInformation(
            "Saved daily attendance for school {SchoolId} on {Date}: {Created} created, {Updated} updated by {UserId}.",
            request.SchoolId, request.Date, result.Created, result.Updated, currentUser.UserId);

        return result;
    }

    private static List<ValidationFailure> ValidateEntries(
        SaveDailyAttendanceCommand request,
        Guid schoolId,
        IReadOnlyDictionary<Guid, Student> studentsById,
        IReadOnlyDictionary<string, AttendanceCode> codesByValue)
    {
        var failures = new List<ValidationFailure>();

        for (var i = 0; i < request.Entries.Count; i++)
        {
            var entry = request.Entries[i];
            var prefix = $"Entries[{i}]";

            if (!studentsById.TryGetValue(entry.StudentId, out var student))
            {
                failures.Add(new ValidationFailure($"{prefix}.StudentId", $"Student '{entry.StudentId}' was not found."));
            }
            else if (!student.IsActive)
            {
                failures.Add(new ValidationFailure($"{prefix}.StudentId", $"Student '{entry.StudentId}' is not active."));
            }
            else if (!student.BelongsTo(schoolId))
            {
                failures.Add(new ValidationFailure($"{prefix}.StudentId", $"Student '{entry.StudentId}' is not enrolled at this school."));
            }

            var codeKey = entry.Code.Trim().ToUpperInvariant();
            if (!codesByValue.ContainsKey(codeKey))
            {
                failures.Add(new ValidationFailure($"{prefix}.Code", $"Attendance code '{entry.Code}' is not a known active code."));
            }
        }

        return failures;
    }

    private async Task<SaveDailyAttendanceResult> PersistAsync(
        SaveDailyAttendanceCommand request,
        IReadOnlyDictionary<Guid, Student> studentsById,
        IReadOnlyDictionary<string, AttendanceCode> codesByValue,
        CancellationToken cancellationToken)
    {
        for (var attempt = 0; ; attempt++)
        {
            var existing = await attendanceRecords
                .GetForStudentsOnDateAsync(studentsById.Keys.ToArray(), request.Date, cancellationToken)
                .ConfigureAwait(false);

            var lines = new List<SavedAttendanceLine>(request.Entries.Count);
            var created = 0;
            var updated = 0;
            var now = clock.UtcNow;
            var actor = currentUser.UserId;

            try
            {
                foreach (var entry in request.Entries)
                {
                    var code = codesByValue[entry.Code.Trim().ToUpperInvariant()];

                    if (existing.TryGetValue(entry.StudentId, out var record))
                    {
                        record.Amend(code, entry.MinutesLate, entry.Note, actor, now);
                        updated++;
                        lines.Add(new SavedAttendanceLine { StudentId = entry.StudentId, Code = code.Code, Outcome = "updated" });
                    }
                    else
                    {
                        var newRecord = AttendanceRecord.Create(
                            Guid.NewGuid(), entry.StudentId, request.SchoolId, request.Date,
                            code, entry.MinutesLate, entry.Note, actor, now);
                        attendanceRecords.Add(newRecord);
                        created++;
                        lines.Add(new SavedAttendanceLine { StudentId = entry.StudentId, Code = code.Code, Outcome = "created" });
                    }
                }

                await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

                return new SaveDailyAttendanceResult
                {
                    SchoolId = request.SchoolId,
                    Date = request.Date,
                    Created = created,
                    Updated = updated,
                    Entries = lines,
                };
            }
            catch (DomainException ex)
            {
                // A rule the structural validator can't see (e.g. minutes-late on an absence code).
                throw new BusinessRuleException(ex.Code, ex.Message);
            }
            catch (ConcurrencyConflictException ex) when (attempt < MaxConcurrencyRetries)
            {
                logger.LogWarning(
                    ex,
                    "Concurrency conflict saving attendance for school {SchoolId} on {Date}; retrying (attempt {Attempt}).",
                    request.SchoolId, request.Date, attempt + 1);
                unitOfWork.DiscardTrackedChanges();
            }
            catch (ConcurrencyConflictException ex)
            {
                throw new ConflictException(
                    "attendance.concurrent_modification",
                    "The attendance for one or more students was modified concurrently. Please retry.",
                    ex);
            }
        }
    }
}
