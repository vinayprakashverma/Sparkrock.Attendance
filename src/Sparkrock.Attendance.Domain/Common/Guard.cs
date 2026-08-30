using System.Runtime.CompilerServices;

namespace Sparkrock.Attendance.Domain.Common;

/// <summary>Small guard helpers for enforcing domain invariants at construction time.</summary>
internal static class Guard
{
    public static string AgainstNullOrWhiteSpace(string? value, string code, [CallerArgumentExpression(nameof(value))] string? name = null)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException(code, $"{name} must be provided.");
        }

        return value.Trim();
    }

    public static string AgainstTooLong(string value, int maxLength, string code, [CallerArgumentExpression(nameof(value))] string? name = null)
    {
        if (value.Length > maxLength)
        {
            throw new DomainException(code, $"{name} must be {maxLength} characters or fewer.");
        }

        return value;
    }

    public static int AgainstNegative(int value, string code, [CallerArgumentExpression(nameof(value))] string? name = null)
    {
        if (value < 0)
        {
            throw new DomainException(code, $"{name} must not be negative.");
        }

        return value;
    }

    public static int AgainstOutOfRange(int value, int min, int max, string code, [CallerArgumentExpression(nameof(value))] string? name = null)
    {
        if (value < min || value > max)
        {
            throw new DomainException(code, $"{name} must be between {min} and {max}.");
        }

        return value;
    }

    public static Guid AgainstEmpty(Guid value, string code, [CallerArgumentExpression(nameof(value))] string? name = null)
    {
        if (value == Guid.Empty)
        {
            throw new DomainException(code, $"{name} must be provided.");
        }

        return value;
    }
}
