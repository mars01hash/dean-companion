using DeenCompanion.Application.Users;
using DeenCompanion.Domain.Identity;
using DeenCompanion.Domain.Users;
using DeenCompanion.Infrastructure.Identity;
using DeenCompanion.Infrastructure.Persistence;
using DeenCompanion.Modules.Identity.Tokens;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DeenCompanion.Modules.Identity;

public enum AuthFailure
{
    EmailAlreadyRegistered,
    InvalidCredentials,
    InvalidRefreshToken,
    PasswordRejected,
}

/// <summary>Outcome of an auth operation: either a response or a failure (with optional field errors).</summary>
public sealed record AuthResult(AuthResponse? Response, AuthFailure? Failure, IReadOnlyDictionary<string, string[]>? Errors = null)
{
    public static AuthResult Ok(AuthResponse response) => new(response, null);

    public static AuthResult Fail(AuthFailure failure, IReadOnlyDictionary<string, string[]>? errors = null) => new(null, failure, errors);
}

/// <summary>
/// Registration, login, refresh-token rotation and logout.
/// Security notes (D-009, SECURITY_AND_PRIVACY.md):
/// * passwords are hashed by ASP.NET Core Identity (PBKDF2) and never logged;
/// * refresh tokens are stored only as SHA-256 hashes and rotate on every use;
/// * presenting an already-used refresh token revokes its whole session family;
/// * failed logins count towards Identity lockout.
/// </summary>
public sealed partial class AuthService(
    AppDbContext db,
    UserManager<ApplicationUser> userManager,
    IUserProvisioning userProvisioning,
    AccessTokenIssuer accessTokens,
    IOptions<JwtOptions> jwtOptions,
    TimeProvider timeProvider,
    ILogger<AuthService> logger)
{
    public async Task<AuthResult> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var now = timeProvider.GetUtcNow();
        var email = request.Email.Trim();

        if (await userManager.FindByEmailAsync(email) is not null)
        {
            return AuthResult.Fail(AuthFailure.EmailAlreadyRegistered);
        }

        // User + profile + preferences + session are created atomically. The
        // retrying execution strategy requires the transaction to run inside it.
        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async ct =>
        {
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync(ct);

            var user = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                UserName = email,
                Email = email,
                CreatedAtUtc = now,
            };

            var created = await userManager.CreateAsync(user, request.Password);
            if (!created.Succeeded)
            {
                await transaction.RollbackAsync(ct);
                return created.Errors.Any(e => e.Code is "DuplicateEmail" or "DuplicateUserName")
                    ? AuthResult.Fail(AuthFailure.EmailAlreadyRegistered)
                    : AuthResult.Fail(AuthFailure.PasswordRejected, ToErrors(created));
            }

            userProvisioning.Provision(user.Id, request.DisplayName, request.Language, now);
            var response = await StartSessionAsync(user.Id, request.Device, now, ct);

            await transaction.CommitAsync(ct);
            LogRegistered(logger, user.Id);
            return AuthResult.Ok(response);
        }, cancellationToken);
    }

    public async Task<AuthResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null)
        {
            return AuthResult.Fail(AuthFailure.InvalidCredentials);
        }

        if (await userManager.IsLockedOutAsync(user))
        {
            LogLockedOut(logger, user.Id);
            return AuthResult.Fail(AuthFailure.InvalidCredentials);
        }

        if (!await userManager.CheckPasswordAsync(user, request.Password))
        {
            await userManager.AccessFailedAsync(user);
            LogFailedLogin(logger, user.Id);
            return AuthResult.Fail(AuthFailure.InvalidCredentials);
        }

        await userManager.ResetAccessFailedCountAsync(user);
        var response = await StartSessionAsync(user.Id, request.Device, timeProvider.GetUtcNow(), cancellationToken);
        return AuthResult.Ok(response);
    }

    public async Task<AuthResult> RefreshAsync(RefreshRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var now = timeProvider.GetUtcNow();
        var hash = RefreshTokenSecret.Hash(request.RefreshToken);

        var current = await db.RefreshTokens.SingleOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);
        if (current is null)
        {
            return AuthResult.Fail(AuthFailure.InvalidRefreshToken);
        }

        if (current.IsRevoked)
        {
            // A rotated or revoked token was presented again: it may have been stolen.
            // Revoke every token in the session so neither party can continue.
            await RevokeFamilyAsync(current.FamilyId, RefreshTokenRevocationReason.ReuseDetected, now, cancellationToken);
            LogReuseDetected(logger, current.UserId, current.FamilyId);
            return AuthResult.Fail(AuthFailure.InvalidRefreshToken);
        }

        if (current.IsExpired(now))
        {
            return AuthResult.Fail(AuthFailure.InvalidRefreshToken);
        }

        var (token, tokenHash) = RefreshTokenSecret.Create();
        var next = new RefreshToken(current.UserId, current.FamilyId, current.DeviceId, tokenHash, now, now.AddDays(jwtOptions.Value.RefreshTokenDays));
        current.Revoke(RefreshTokenRevocationReason.Rotated, now, next.Id);
        db.RefreshTokens.Add(next);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Two concurrent refreshes with the same token: only the first wins.
            return AuthResult.Fail(AuthFailure.InvalidRefreshToken);
        }

        var access = accessTokens.Issue(current.UserId, current.FamilyId);
        return AuthResult.Ok(new AuthResponse(access.Token, access.ExpiresAtUtc, token, next.ExpiresAtUtc, "Bearer", current.UserId));
    }

    /// <summary>Revokes the caller's session (all refresh tokens in its family).</summary>
    public async Task LogoutAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken)
    {
        var revoked = await db.RefreshTokens
            .Where(t => t.UserId == userId && t.FamilyId == sessionId && t.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        var now = timeProvider.GetUtcNow();
        foreach (var token in revoked)
        {
            token.Revoke(RefreshTokenRevocationReason.Logout, now);
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<AuthResponse> StartSessionAsync(Guid userId, DeviceInfo? device, DateTimeOffset now, CancellationToken cancellationToken)
    {
        Guid? deviceId = null;
        if (device is not null)
        {
            var existing = await db.UserDevices.SingleOrDefaultAsync(
                d => d.UserId == userId && d.InstallId == device.InstallId, cancellationToken);
            if (existing is null)
            {
                existing = new UserDevice(userId, device.InstallId, device.Platform, device.Name, now);
                db.UserDevices.Add(existing);
            }
            else
            {
                existing.Touch(device.Platform, device.Name, now);
            }

            deviceId = existing.Id;
        }

        var familyId = Guid.NewGuid();
        var (token, tokenHash) = RefreshTokenSecret.Create();
        var refresh = new RefreshToken(userId, familyId, deviceId, tokenHash, now, now.AddDays(jwtOptions.Value.RefreshTokenDays));
        db.RefreshTokens.Add(refresh);
        await db.SaveChangesAsync(cancellationToken);

        var access = accessTokens.Issue(userId, familyId);
        return new AuthResponse(access.Token, access.ExpiresAtUtc, token, refresh.ExpiresAtUtc, "Bearer", userId);
    }

    private async Task RevokeFamilyAsync(Guid familyId, RefreshTokenRevocationReason reason, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var active = await db.RefreshTokens
            .Where(t => t.FamilyId == familyId && t.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);
        foreach (var token in active)
        {
            token.Revoke(reason, now);
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static Dictionary<string, string[]> ToErrors(IdentityResult result) =>
        new()
        {
            ["password"] = result.Errors.Select(e => e.Description).ToArray(),
        };

    [LoggerMessage(Level = LogLevel.Information, Message = "User {UserId} registered")]
    private static partial void LogRegistered(ILogger logger, Guid userId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Failed login for user {UserId}")]
    private static partial void LogFailedLogin(ILogger logger, Guid userId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Login attempt for locked-out user {UserId}")]
    private static partial void LogLockedOut(ILogger logger, Guid userId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Refresh token reuse detected for user {UserId}; session {SessionId} revoked")]
    private static partial void LogReuseDetected(ILogger logger, Guid userId, Guid sessionId);
}
