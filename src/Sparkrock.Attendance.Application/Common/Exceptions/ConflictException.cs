namespace Sparkrock.Attendance.Application.Common.Exceptions;

/// <summary>
/// The write lost a race with a concurrent modification (optimistic-concurrency token mismatch
/// or a unique-key collision that survived a retry). Maps to HTTP 409.
/// </summary>
public sealed class ConflictException(string code, string message, Exception? innerException = null)
    : Exception(message, innerException)
{
    public string Code { get; } = code;
}
