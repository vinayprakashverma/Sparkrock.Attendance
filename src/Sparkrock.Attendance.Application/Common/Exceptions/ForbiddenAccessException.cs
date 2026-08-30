namespace Sparkrock.Attendance.Application.Common.Exceptions;

/// <summary>The caller is authenticated but not permitted to act on the target school/student. Maps to HTTP 403.</summary>
public sealed class ForbiddenAccessException(string message) : Exception(message);
