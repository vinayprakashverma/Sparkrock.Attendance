using FluentValidation.Results;

namespace Sparkrock.Attendance.Application.Common.Exceptions;

/// <summary>Input failed structural validation. Maps to HTTP 400 with a field-keyed error map.</summary>
public sealed class ValidationException : Exception
{
    public ValidationException()
        : base("One or more validation failures occurred.")
        => Errors = new Dictionary<string, string[]>();

    public ValidationException(IEnumerable<ValidationFailure> failures)
        : this()
        => Errors = failures
            .GroupBy(f => f.PropertyName, f => f.ErrorMessage)
            .ToDictionary(g => g.Key, g => g.Distinct().ToArray(), StringComparer.Ordinal);

    public IReadOnlyDictionary<string, string[]> Errors { get; }
}
