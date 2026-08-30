namespace Sparkrock.Attendance.Application.Abstractions;

/// <summary>
/// Abstracts "now" so date-window rules and "current school year" resolution are testable.
/// <see cref="Today"/> is evaluated in the configured operating time zone, not UTC.
/// </summary>
public interface IDateTimeProvider
{
    DateTimeOffset UtcNow { get; }

    DateOnly Today { get; }
}
