namespace Sparkrock.Attendance.Application.Common.Exceptions;

/// <summary>
/// A request was well-formed but violates a business rule (inactive school, unknown attendance
/// code, out-of-window date, cross-school student, ...). Maps to HTTP 422.
/// </summary>
public sealed class BusinessRuleException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}
