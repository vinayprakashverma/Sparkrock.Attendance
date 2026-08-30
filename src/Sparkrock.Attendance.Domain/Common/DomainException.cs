namespace Sparkrock.Attendance.Domain.Common;

/// <summary>
/// Raised when a domain invariant or business rule is violated.
/// Carries a stable <see cref="Code"/> so outer layers can map it to a transport concern
/// (e.g. an RFC 7807 problem type) without string-matching the message.
/// </summary>
public class DomainException : Exception
{
    public DomainException(string code, string message) : base(message)
    {
        Code = code;
    }

    /// <summary>Stable, machine-readable error identifier (e.g. <c>attendance.minutes_late_negative</c>).</summary>
    public string Code { get; }
}
