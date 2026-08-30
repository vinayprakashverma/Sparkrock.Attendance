namespace Sparkrock.Attendance.Infrastructure.Persistence.ReferenceData;

/// <summary>
/// The baseline set of attendance codes, seeded into every database via the initial migration.
/// Districts can add or deactivate codes, but these give the system a working vocabulary and
/// match the concepts implied by the legacy <c>AttendanceCodes</c> table (IsAbsent / IsExcused).
/// </summary>
internal static class AttendanceCodeSeed
{
    public sealed record Definition(Guid Id, string Code, string Description, bool IsAbsence, bool IsExcused);

    public static readonly IReadOnlyList<Definition> All =
    [
        new(new Guid("a0000000-0000-0000-0000-000000000001"), "P", "Present", IsAbsence: false, IsExcused: false),
        new(new Guid("a0000000-0000-0000-0000-000000000002"), "A", "Absent - unexcused", IsAbsence: true, IsExcused: false),
        new(new Guid("a0000000-0000-0000-0000-000000000003"), "E", "Absent - excused", IsAbsence: true, IsExcused: true),
        new(new Guid("a0000000-0000-0000-0000-000000000004"), "T", "Tardy", IsAbsence: false, IsExcused: false),
        new(new Guid("a0000000-0000-0000-0000-000000000005"), "ISS", "In-school suspension", IsAbsence: false, IsExcused: false),
        new(new Guid("a0000000-0000-0000-0000-000000000006"), "OSS", "Out-of-school suspension", IsAbsence: true, IsExcused: false),
    ];
}
