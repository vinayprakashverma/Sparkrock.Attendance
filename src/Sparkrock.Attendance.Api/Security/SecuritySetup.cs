using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;

namespace Sparkrock.Attendance.Api.Security;

internal static class SecuritySetup
{
    public const string BearerScheme = JwtBearerDefaults.AuthenticationScheme;

    public static IServiceCollection AddApiSecurity(this IServiceCollection services, IConfiguration configuration)
    {
        var jwt = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();

        services.AddAuthentication(BearerScheme)
            .AddJwtBearer(BearerScheme, options =>
            {
                options.RequireHttpsMetadata = jwt.RequireHttpsMetadata;
                options.MapInboundClaims = false;

                if (jwt.HasAuthority)
                {
                    options.Authority = jwt.Authority;
                    options.Audience = jwt.Audience;
                    options.TokenValidationParameters = BaseValidationParameters(jwt);
                }
                else if (jwt.HasSymmetricKey)
                {
                    var parameters = BaseValidationParameters(jwt);
                    parameters.IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey!));
                    parameters.ValidateIssuerSigningKey = true;
                    options.TokenValidationParameters = parameters;
                }
                else
                {
                    // No IdP and no dev key configured: tokens cannot be validated, so every
                    // authenticated endpoint will return 401. This is intentional fail-closed behaviour.
                    options.TokenValidationParameters = new TokenValidationParameters { ValidateActor = true, RequireSignedTokens = true };
                }
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(AttendancePolicies.ReadAttendance, policy => policy
                .RequireAuthenticatedUser()
                .RequireAssertion(ctx => HasScope(ctx, AttendanceClaimTypes.ReadScope) || HasScope(ctx, AttendanceClaimTypes.WriteScope)))
            .AddPolicy(AttendancePolicies.WriteAttendance, policy => policy
                .RequireAuthenticatedUser()
                .RequireAssertion(ctx => HasScope(ctx, AttendanceClaimTypes.WriteScope)));

        return services;

        static TokenValidationParameters BaseValidationParameters(JwtOptions jwt) => new()
        {
            ValidateIssuer = !string.IsNullOrWhiteSpace(jwt.Issuer),
            ValidIssuer = jwt.Issuer,
            ValidateAudience = !string.IsNullOrWhiteSpace(jwt.Audience),
            ValidAudience = jwt.Audience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
        };
    }

    private static bool HasScope(AuthorizationHandlerContext context, string scope)
    {
        foreach (var claim in context.User.FindAll(AttendanceClaimTypes.Scope))
        {
            if (claim.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains(scope, StringComparer.Ordinal))
            {
                return true;
            }
        }

        return context.User.HasClaim(AttendanceClaimTypes.Scope, scope);
    }
}
