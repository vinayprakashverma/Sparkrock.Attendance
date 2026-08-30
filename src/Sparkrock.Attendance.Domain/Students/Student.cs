using Sparkrock.Attendance.Domain.Common;

namespace Sparkrock.Attendance.Domain.Students;

/// <summary>
/// A student enrolled at a single school. For the attendance use cases we only need identity,
/// the owning school, and whether the enrolment is active.
/// </summary>
public sealed class Student : Entity
{
    private Student()
    {
    }

    private Student(Guid id, Guid schoolId, string firstName, string lastName, string? grade, DateOnly? dateOfBirth, bool isActive)
        : base(id)
    {
        SchoolId = Guard.AgainstEmpty(schoolId, "student.school_required");
        FirstName = Guard.AgainstNullOrWhiteSpace(firstName, "student.first_name_required");
        LastName = Guard.AgainstNullOrWhiteSpace(lastName, "student.last_name_required");
        Grade = string.IsNullOrWhiteSpace(grade) ? null : grade.Trim();
        DateOfBirth = dateOfBirth;
        IsActive = isActive;
    }

    public Guid SchoolId { get; private set; }

    public string FirstName { get; private set; } = null!;

    public string LastName { get; private set; } = null!;

    public string? Grade { get; private set; }

    public DateOnly? DateOfBirth { get; private set; }

    public bool IsActive { get; private set; }

    public string DisplayName => $"{LastName}, {FirstName}";

    public static Student Create(
        Guid id,
        Guid schoolId,
        string firstName,
        string lastName,
        string? grade = null,
        DateOnly? dateOfBirth = null,
        bool isActive = true)
        => new(id, schoolId, firstName, lastName, grade, dateOfBirth, isActive);

    public bool BelongsTo(Guid schoolId) => SchoolId == schoolId;
}
