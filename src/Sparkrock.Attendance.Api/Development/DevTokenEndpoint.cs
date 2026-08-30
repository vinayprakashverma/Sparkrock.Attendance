using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Sparkrock.Attendance.Api.Security;

namespace Sparkrock.Attendance.Api.Development;

/// <summary>
/// Development-only helper that mints a signed bearer token so the API can be exercised without
/// a real identity provider. Mapped only when the environment is Development and a symmetric
/// <c>Jwt:SigningKey</c> is configured.
/// </summary>
internal static class DevTokenEndpoint
{
    public static void MapDevTokenEndpoint(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
        {
            return;
        }

        var jwt = app.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>();
        if (jwt is null || !jwt.HasSymmetricKey)
        {
            return;
        }

        app.MapPost("/dev/token", (DevTokenRequest request) =>
        {
            var credentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey!)),
                SecurityAlgorithms.HmacSha256);

            var claims = new List<Claim>
            {
                new(JwtRegisteredClaimNames.Sub, request.UserId ?? "dev-user"),
                new("name", request.UserId ?? "Dev User"),
                new(AttendanceClaimTypes.Scope, request.Scope ?? "attendance:read attendance:write"),
            };

            foreach (var schoolId in request.SchoolIds ?? [])
            {
                claims.Add(new Claim(AttendanceClaimTypes.SchoolId, schoolId.ToString()));
            }

            if (request.DistrictAdmin)
            {
                claims.Add(new Claim(AttendanceClaimTypes.DistrictAdmin, "true"));
            }

            var token = new JwtSecurityToken(
                issuer: jwt.Issuer,
                audience: jwt.Audience,
                claims: claims,
                expires: DateTime.UtcNow.AddHours(8),
                signingCredentials: credentials);

            return Results.Ok(new { access_token = new JwtSecurityTokenHandler().WriteToken(token), token_type = "Bearer" });
        })
        .AllowAnonymous()
        .ExcludeFromDescription();
    }
}

internal sealed record DevTokenRequest
{
    public string? UserId { get; init; }

    public string? Scope { get; init; }

    public IReadOnlyList<Guid>? SchoolIds { get; init; }

    public bool DistrictAdmin { get; init; }
}
