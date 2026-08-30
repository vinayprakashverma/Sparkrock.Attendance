using Sparkrock.Attendance.Application.Abstractions.Messaging;

namespace Sparkrock.Attendance.Application.Attendance.GetChronicAbsenceStatus;

/// <summary>
/// Returns whether a student is chronically absent for a school year (defaulting to the one
/// that contains "today"), along with the counts and threshold behind the decision.
/// </summary>
public sealed record GetChronicAbsenceStatusQuery : IRequest<ChronicAbsenceStatusResponse>
{
    public Guid StudentId { get; init; }

    public string? SchoolYear { get; init; }
}
