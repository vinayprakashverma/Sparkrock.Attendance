namespace Sparkrock.Attendance.Api.Security;

/// <summary>Claim types the API understands on an incoming bearer token.</summary>
public static class AttendanceClaimTypes
{
    /// <summary>Repeatable. A school GUID the caller is scoped to.</summary>
    public const string SchoolId = "school_id";

    /// <summary>Boolean-ish ("true"). Caller may act across all schools.</summary>
    public const string DistrictAdmin = "attendance:district_admin";

    /// <summary>Scope/permission values (space- or multi-valued): <c>attendance:read</c>, <c>attendance:write</c>.</summary>
    public const string Scope = "scope";

    public const string ReadScope = "attendance:read";

    public const string WriteScope = "attendance:write";
}

public static class AttendancePolicies
{
    public const string ReadAttendance = "AttendanceRead";

    public const string WriteAttendance = "AttendanceWrite";
}
