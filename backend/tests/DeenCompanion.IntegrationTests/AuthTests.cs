using System.Net;
using System.Net.Http.Json;
using DeenCompanion.Domain.Identity;
using DeenCompanion.IntegrationTests.Infrastructure;
using DeenCompanion.Modules.Identity.Tokens;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DeenCompanion.IntegrationTests;

[Collection(ApiTestGroup.Name)]
public sealed class AuthTests(ApiFactory factory)
{
    private readonly ApiClient _api = new(factory.CreateClient());

    [Fact]
    public async Task Register_creates_account_with_default_profile_and_preferences()
    {
        var (email, auth) = await _api.RegisterAsync(language: "ar", displayName: "  Test User ");

        Assert.Equal("Bearer", auth.TokenType);
        Assert.False(string.IsNullOrEmpty(auth.AccessToken));
        Assert.False(string.IsNullOrEmpty(auth.RefreshToken));
        Assert.True(auth.AccessTokenExpiresAtUtc < auth.RefreshTokenExpiresAtUtc);

        var me = await _api.GetMeAsync(auth.AccessToken);
        Assert.Equal(auth.UserId, me.UserId);
        Assert.Equal(email, me.Email);
        Assert.Equal("Test User", me.Profile.DisplayName);
        Assert.Equal("ar", me.Preferences.Language);
        Assert.Equal("Asia/Dhaka", me.Preferences.TimeZoneId);
        Assert.False(me.Preferences.NotificationsEnabled);
    }

    [Fact]
    public async Task Passwords_and_refresh_tokens_are_stored_only_as_hashes()
    {
        var (_, auth) = await _api.RegisterAsync();

        var (passwordHash, tokenHashes) = await factory.WithDbAsync(async db =>
        {
            var hash = await db.Users.Where(u => u.Id == auth.UserId).Select(u => u.PasswordHash).SingleAsync();
            var tokens = await db.RefreshTokens.Where(t => t.UserId == auth.UserId).Select(t => t.TokenHash).ToListAsync();
            return (hash, tokens);
        });

        Assert.NotNull(passwordHash);
        Assert.DoesNotContain(ApiClient.ValidPassword, passwordHash, StringComparison.Ordinal);
        Assert.Equal(0x01, Convert.FromBase64String(passwordHash)[0]); // Identity v3 format (PBKDF2)

        var stored = Assert.Single(tokenHashes);
        Assert.NotEqual(auth.RefreshToken, stored);
        Assert.Equal(RefreshTokenSecret.Hash(auth.RefreshToken), stored);
    }

    [Fact]
    public async Task Duplicate_email_is_rejected_with_409()
    {
        var (email, _) = await _api.RegisterAsync();

        using var response = await _api.RegisterRawAsync(new { email = email.ToUpperInvariant(), password = ApiClient.ValidPassword });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Theory]
    [InlineData("not-an-email", ApiClient.ValidPassword)]
    [InlineData("valid@example.test", "short")]
    [InlineData("valid@example.test", "aaaaaaaaaaaa")] // fewer than 4 unique characters
    public async Task Register_rejects_invalid_input(string email, string password)
    {
        using var response = await _api.RegisterRawAsync(new { email, password });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(ApiClient.Json);
        Assert.NotNull(problem);
        Assert.NotEmpty(problem.Errors);
    }

    [Fact]
    public async Task Login_succeeds_with_correct_password_and_fails_generically_otherwise()
    {
        var (email, _) = await _api.RegisterAsync();

        using var ok = await _api.LoginRawAsync(email, ApiClient.ValidPassword);
        using var wrongPassword = await _api.LoginRawAsync(email, "wrong-password-123");
        using var unknownUser = await _api.LoginRawAsync(ApiClient.NewEmail("nobody"), "wrong-password-123");

        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownUser.StatusCode);

        // Same message for unknown user and wrong password (no account enumeration via login).
        var a = await wrongPassword.Content.ReadFromJsonAsync<ProblemDetails>(ApiClient.Json);
        var b = await unknownUser.Content.ReadFromJsonAsync<ProblemDetails>(ApiClient.Json);
        Assert.Equal(a!.Title, b!.Title);
    }

    [Fact]
    public async Task Account_locks_after_five_failed_logins()
    {
        var (email, _) = await _api.RegisterAsync();
        for (var i = 0; i < 5; i++)
        {
            using var failed = await _api.LoginRawAsync(email, "wrong-password-123");
            Assert.Equal(HttpStatusCode.Unauthorized, failed.StatusCode);
        }

        using var correctButLocked = await _api.LoginRawAsync(email, ApiClient.ValidPassword);

        Assert.Equal(HttpStatusCode.Unauthorized, correctButLocked.StatusCode);
    }

    [Fact]
    public async Task Refresh_rotates_the_refresh_token()
    {
        var (_, first) = await _api.RegisterAsync();

        var second = await _api.RefreshAsync(first.RefreshToken);

        Assert.NotEqual(first.RefreshToken, second.RefreshToken);
        Assert.Equal(first.UserId, second.UserId);
        Assert.Equal(first.UserId, (await _api.GetMeAsync(second.AccessToken)).UserId);

        var rotated = await factory.WithDbAsync(db => db.RefreshTokens
            .SingleAsync(t => t.TokenHash == RefreshTokenSecret.Hash(first.RefreshToken)));
        Assert.Equal(RefreshTokenRevocationReason.Rotated, rotated.RevokedReason);
        Assert.NotNull(rotated.ReplacedByTokenId);
    }

    [Fact]
    public async Task Reusing_a_rotated_refresh_token_revokes_the_whole_session()
    {
        var (_, first) = await _api.RegisterAsync();
        var second = await _api.RefreshAsync(first.RefreshToken);

        using var reuse = await _api.RefreshRawAsync(first.RefreshToken);
        using var afterReuse = await _api.RefreshRawAsync(second.RefreshToken);
        using var meAfterReuse = await _api.SendAsync(HttpMethod.Get, "/api/v1/users/me", second.AccessToken);

        Assert.Equal(HttpStatusCode.Unauthorized, reuse.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, afterReuse.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, meAfterReuse.StatusCode);
    }

    [Fact]
    public async Task Unknown_refresh_token_is_rejected()
    {
        using var response = await _api.RefreshRawAsync("not-a-real-token");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Logout_revokes_the_session_immediately()
    {
        var (_, auth) = await _api.RegisterAsync();

        using var logout = await _api.SendAsync(HttpMethod.Post, "/api/v1/auth/logout", auth.AccessToken);
        using var meAfterLogout = await _api.SendAsync(HttpMethod.Get, "/api/v1/users/me", auth.AccessToken);
        using var refreshAfterLogout = await _api.RefreshRawAsync(auth.RefreshToken);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, meAfterLogout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, refreshAfterLogout.StatusCode);
    }

    [Fact]
    public async Task Logout_only_ends_the_current_session()
    {
        var (email, phone) = await _api.RegisterAsync();
        using var loginResponse = await _api.LoginRawAsync(email, ApiClient.ValidPassword);
        var tablet = (await loginResponse.Content.ReadFromJsonAsync<Modules.Identity.AuthResponse>(ApiClient.Json))!;

        using var logout = await _api.SendAsync(HttpMethod.Post, "/api/v1/auth/logout", phone.AccessToken);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(tablet.UserId, (await _api.GetMeAsync(tablet.AccessToken)).UserId);
    }

    [Fact]
    public async Task Protected_endpoints_reject_missing_or_tampered_tokens()
    {
        var (_, auth) = await _api.RegisterAsync();
        var tampered = auth.AccessToken[..^4] + (auth.AccessToken.EndsWith("AAAA", StringComparison.Ordinal) ? "BBBB" : "AAAA");

        using var missing = await _api.SendAsync(HttpMethod.Get, "/api/v1/users/me", null);
        using var bad = await _api.SendAsync(HttpMethod.Get, "/api/v1/users/me", tampered);
        using var garbage = await _api.SendAsync(HttpMethod.Get, "/api/v1/users/me", "garbage");

        Assert.Equal(HttpStatusCode.Unauthorized, missing.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, bad.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, garbage.StatusCode);
    }

    [Fact]
    public async Task Auth_endpoints_are_rate_limited()
    {
        await using var limited = factory.WithWebHostBuilder(b => b.UseSetting("RateLimiting:Auth:PermitLimit", "3"));
        var api = new ApiClient(limited.CreateClient());

        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 4; i++)
        {
            using var response = await api.LoginRawAsync(ApiClient.NewEmail(), "wrong-password-123");
            statuses.Add(response.StatusCode);
        }

        Assert.Equal([HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.TooManyRequests], statuses);
    }
}
