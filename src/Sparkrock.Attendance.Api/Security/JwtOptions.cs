namespace Sparkrock.Attendance.Api.Security;

/// <summary>Bearer-token validation settings, bound from the <c>Jwt</c> section.</summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    /// <summary>OIDC authority. When set, tokens are validated against its discovery document.</summary>
    public string? Authority { get; set; }

    public string? Audience { get; set; }

    public string? Issuer { get; set; }

    /// <summary>
    /// Symmetric signing key for local development only (no IdP). Ignored when <see cref="Authority"/> is set.
    /// Supply via user-secrets / environment, never in a committed appsettings file.
    /// </summary>
    public string? SigningKey { get; set; }

    public bool RequireHttpsMetadata { get; set; } = true;

    public bool HasAuthority => !string.IsNullOrWhiteSpace(Authority);

    public bool HasSymmetricKey => !string.IsNullOrWhiteSpace(SigningKey);
}
