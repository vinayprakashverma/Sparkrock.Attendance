namespace Sparkrock.Attendance.Application.Common.Exceptions;

/// <summary>A referenced resource does not exist. Maps to HTTP 404.</summary>
public sealed class NotFoundException(string resource, object key)
    : Exception($"{resource} '{key}' was not found.")
{
    public string Resource { get; } = resource;

    public object Key { get; } = key;
}
