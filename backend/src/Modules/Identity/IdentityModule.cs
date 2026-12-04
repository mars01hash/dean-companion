using System.Threading.RateLimiting;
using DeenCompanion.Application.Common;
using DeenCompanion.Infrastructure.Identity;
using DeenCompanion.Infrastructure.Persistence;
using DeenCompanion.Modules.Identity.Tokens;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace DeenCompanion.Modules.Identity;

public static class IdentityModule
{
    public static IServiceCollection AddIdentityModule(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .Validate(o => !JwtOptions.IsPlaceholder(o.Issuer) && !JwtOptions.IsPlaceholder(o.Audience), "Jwt:Issuer and Jwt:Audience must be configured.")
            .Validate(o => o.HasValidSigningKey(), $"Jwt:SigningKey must be configured with at least {JwtOptions.MinSigningKeyBytes} bytes (use user-secrets or an environment variable).")
            .Validate(o => o.AccessTokenMinutes is > 0 and <= 60, "Jwt:AccessTokenMinutes must be between 1 and 60.")
            .Validate(o => o.RefreshTokenDays is > 0 and <= 90, "Jwt:RefreshTokenDays must be between 1 and 90.")
            .ValidateOnStart();

        services.AddOptions<AuthRateLimitOptions>()
            .Bind(configuration.GetSection(AuthRateLimitOptions.SectionName))
            .Validate(o => o.PermitLimit > 0 && o.WindowSeconds > 0, "RateLimiting:Auth values must be positive.")
            .ValidateOnStart();

        // ASP.NET Core Identity: user store + PBKDF2 password hashing + lockout.
        services
            .AddIdentityCore<ApplicationUser>(options =>
            {
                // NIST SP 800-63B style: length over composition rules (D-027).
                options.Password.RequiredLength = AuthRules.PasswordMinLength;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequiredUniqueChars = 4;
                options.User.RequireUniqueEmail = true;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddEntityFrameworkStores<AppDbContext>();

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUser>();
        services.AddSingleton<AccessTokenIssuer>();
        services.AddScoped<AuthService>();
        services.AddValidatorsFromAssemblyContaining<RegisterRequestValidator>(includeInternalTypes: true);

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwtOptions) =>
            {
                var jwt = jwtOptions.Value;
                bearer.MapInboundClaims = false;
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = jwt.Issuer,
                    ValidAudience = jwt.Audience,
                    IssuerSigningKey = AccessTokenIssuer.CreateSigningKey(jwt.SigningKey),
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = AuthClaimTypes.Subject,
                };
                bearer.Events = new JwtBearerEvents { OnTokenValidated = ValidateSessionIsActiveAsync };
            });

        services.AddAuthorization();

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(IdentityEndpoints.AuthRateLimitPolicy, httpContext =>
            {
                var limits = httpContext.RequestServices.GetRequiredService<IOptions<AuthRateLimitOptions>>().Value;
                var clientKey = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                return RateLimitPartition.GetFixedWindowLimiter(clientKey, _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = limits.PermitLimit,
                    Window = TimeSpan.FromSeconds(limits.WindowSeconds),
                    QueueLimit = 0,
                });
            });
            options.OnRejected = async (context, cancellationToken) =>
            {
                var problems = context.HttpContext.RequestServices.GetRequiredService<IProblemDetailsService>();
                await problems.WriteAsync(new ProblemDetailsContext
                {
                    HttpContext = context.HttpContext,
                    ProblemDetails = new ProblemDetails
                    {
                        Status = StatusCodes.Status429TooManyRequests,
                        Title = "Too many attempts. Please wait a moment and try again.",
                    },
                });
            };
        });

        return services;
    }

    /// <summary>
    /// Rejects access tokens whose session was revoked (logout or token reuse), so
    /// logout takes effect immediately rather than when the access token expires.
    /// </summary>
    private static async Task ValidateSessionIsActiveAsync(TokenValidatedContext context)
    {
        var sid = context.Principal?.FindFirst(AuthClaimTypes.SessionId)?.Value;
        var sub = context.Principal?.FindFirst(AuthClaimTypes.Subject)?.Value;
        if (!Guid.TryParse(sid, out var sessionId) || !Guid.TryParse(sub, out var userId))
        {
            context.Fail("Token is missing session or subject.");
            return;
        }

        var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
        var now = context.HttpContext.RequestServices.GetRequiredService<TimeProvider>().GetUtcNow();
        var active = await db.RefreshTokens.AnyAsync(
            t => t.FamilyId == sessionId && t.UserId == userId && t.RevokedAtUtc == null && t.ExpiresAtUtc > now,
            context.HttpContext.RequestAborted);

        if (!active)
        {
            context.Fail("Session is no longer active.");
        }
    }
}
