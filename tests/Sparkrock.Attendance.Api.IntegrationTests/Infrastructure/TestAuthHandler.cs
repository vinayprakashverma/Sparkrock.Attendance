using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Sparkrock.Attendance.Api.Security;

namespace Sparkrock.Attendance.Api.IntegrationTests.Infrastructure;

/// <summary>
/// Test authentication scheme. Builds a principal from <c>X-Test-*</c> request headers so each
/// test can act as a specific user; requests without <c>X-Test-User</c> stay anonymous (→ 401).
/// </summary>
internal sealed class TestAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "Test";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("X-Test-User", out var user) || string.IsNullOrWhiteSpace(user))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.ToString()),
            new(ClaimTypes.Name, user.ToString()),
        };

        if (Request.Headers.TryGetValue("X-Test-Scope", out var scope) && !string.IsNullOrWhiteSpace(scope))
        {
            claims.Add(new Claim(AttendanceClaimTypes.Scope, scope.ToString()));
        }

        foreach (var schoolId in Request.Headers["X-Test-SchoolId"].ToString().Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            claims.Add(new Claim(AttendanceClaimTypes.SchoolId, schoolId));
        }

        if (Request.Headers.TryGetValue("X-Test-DistrictAdmin", out var admin) && admin == "true")
        {
            claims.Add(new Claim(AttendanceClaimTypes.DistrictAdmin, "true"));
        }

        var identity = new ClaimsIdentity(claims, SchemeName);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
