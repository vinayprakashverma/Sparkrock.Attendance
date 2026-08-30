using System.Security.Claims;
using Sparkrock.Attendance.Application.Abstractions;

namespace Sparkrock.Attendance.Api.Security;

/// <summary>Adapts the authenticated <see cref="ClaimsPrincipal"/> to the Application's <see cref="ICurrentUser"/>.</summary>
internal sealed class CurrentUser : ICurrentUser
{
    private readonly ClaimsPrincipal? _principal;

    public CurrentUser(IHttpContextAccessor httpContextAccessor)
    {
        _principal = httpContextAccessor.HttpContext?.User;
        SchoolIds = ParseSchoolIds(_principal);
    }

    public bool IsAuthenticated => _principal?.Identity?.IsAuthenticated == true;

    public string UserId =>
        _principal?.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? _principal?.FindFirstValue("sub")
        ?? "anonymous";

    public string DisplayName =>
        _principal?.FindFirstValue(ClaimTypes.Name)
        ?? _principal?.FindFirstValue("name")
        ?? UserId;

    public bool IsDistrictAdmin =>
        string.Equals(_principal?.FindFirstValue(AttendanceClaimTypes.DistrictAdmin), "true", StringComparison.OrdinalIgnoreCase)
        || _principal?.IsInRole("district-admin") == true;

    public IReadOnlyCollection<Guid> SchoolIds { get; }

    public bool CanAccessSchool(Guid schoolId) => IsDistrictAdmin || SchoolIds.Contains(schoolId);

    private static IReadOnlyCollection<Guid> ParseSchoolIds(ClaimsPrincipal? principal)
    {
        if (principal is null)
        {
            return [];
        }

        return principal.FindAll(AttendanceClaimTypes.SchoolId)
            .Select(c => Guid.TryParse(c.Value, out var id) ? id : (Guid?)null)
            .Where(id => id is not null)
            .Select(id => id!.Value)
            .Distinct()
            .ToArray();
    }
}
