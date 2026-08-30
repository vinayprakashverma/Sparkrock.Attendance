namespace Sparkrock.Attendance.Application.Common.Exceptions;

/// <summary>
/// Raised by the persistence layer when a write hit an optimistic-concurrency-token mismatch
/// or a unique-key collision. Application handlers may catch this to retry; if retries are
/// exhausted it should surface to the caller as a <see cref="ConflictException"/>.
/// </summary>
public sealed class ConcurrencyConflictException(string message, Exception? innerException = null)
    : Exception(message, innerException);
