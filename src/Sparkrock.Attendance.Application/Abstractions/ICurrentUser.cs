namespace Sparkrock.Attendance.Application.Abstractions;

/// <summary>
/// The authenticated caller. The legacy application had no concept of a user — every writer
/// acted as the shared <c>SYSTEM_USER</c> DB login and could touch any school. Handlers now use
/// this to attribute writes and to enforce school scoping.
/// </summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }

    /// <summary>Stable identifier for the principal (used for audit columns).</summary>
    string UserId { get; }

    /// <summary>Human-readable name for audit/display.</summary>
    string DisplayName { get; }

    /// <summary>Caller may act across every school (district/administrator role).</summary>
    bool IsDistrictAdmin { get; }

    /// <summary>Schools the caller is explicitly scoped to.</summary>
    IReadOnlyCollection<Guid> SchoolIds { get; }

    bool CanAccessSchool(Guid schoolId);
}
