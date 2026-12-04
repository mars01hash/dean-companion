using System.Text;

namespace DeenCompanion.Modules.Identity;

/// <summary>JWT settings (configuration section "Jwt"). The signing key is a secret.</summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";
    public const int MinSigningKeyBytes = 32; // 256-bit HMAC-SHA256 key

    public string Issuer { get; set; } = string.Empty;

    public string Audience { get; set; } = string.Empty;

    public string SigningKey { get; set; } = string.Empty;

    /// <summary>Access token lifetime. Short by design (D-009).</summary>
    public int AccessTokenMinutes { get; set; } = 15;

    /// <summary>Refresh token lifetime; each rotation starts a new period.</summary>
    public int RefreshTokenDays { get; set; } = 30;

    internal static bool IsPlaceholder(string value) =>
        string.IsNullOrWhiteSpace(value) || value.StartsWith("REPLACE", StringComparison.Ordinal);

    internal bool HasValidSigningKey() =>
        !IsPlaceholder(SigningKey) && Encoding.UTF8.GetByteCount(SigningKey) >= MinSigningKeyBytes;
}

/// <summary>Rate limit for anonymous auth endpoints (configuration section "RateLimiting:Auth").</summary>
public sealed class AuthRateLimitOptions
{
    public const string SectionName = "RateLimiting:Auth";

    /// <summary>Requests allowed per client IP per window.</summary>
    public int PermitLimit { get; set; } = 10;

    public int WindowSeconds { get; set; } = 60;
}
