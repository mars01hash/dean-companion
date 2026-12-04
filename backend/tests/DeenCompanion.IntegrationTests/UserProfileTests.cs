using System.Net;
using System.Net.Http.Json;
using DeenCompanion.Domain.Users;
using DeenCompanion.IntegrationTests.Infrastructure;
using DeenCompanion.Modules.UserProfile;
using Microsoft.EntityFrameworkCore;

namespace DeenCompanion.IntegrationTests;

[Collection(ApiTestGroup.Name)]
public sealed class UserProfileTests(ApiFactory factory)
{
    private readonly ApiClient _api = new(factory.CreateClient());

    [Fact]
    public async Task Profile_update_persists()
    {
        var (_, auth) = await _api.RegisterAsync();

        using var response = await _api.SendAsync(HttpMethod.Put, "/api/v1/users/me/profile", auth.AccessToken,
            new { displayName = "Amina", learningLevel = "Intermediate" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var me = await _api.GetMeAsync(auth.AccessToken);
        Assert.Equal("Amina", me.Profile.DisplayName);
        Assert.Equal(LearningLevel.Intermediate, me.Profile.LearningLevel);
    }

    [Fact]
    public async Task Preferences_update_persists_in_database()
    {
        var (_, auth) = await _api.RegisterAsync();

        using var response = await _api.SendAsync(HttpMethod.Put, "/api/v1/users/me/preferences", auth.AccessToken, ApiClient.ValidPreferences());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var stored = await factory.WithDbAsync(db => db.UserPreferences.AsNoTracking().SingleAsync(p => p.UserId == auth.UserId));
        Assert.Equal("bn", stored.Language);
        Assert.Equal(ThemeMode.Dark, stored.ThemeMode);
        Assert.Equal("Asia/Dhaka", stored.TimeZoneId);
        Assert.Equal(4, stored.DailyTaskLimit);
        Assert.Equal(10, stored.PreferredTaskDurationMinutes);
        Assert.True(stored.NotificationsEnabled);
        Assert.Equal(new TimeOnly(22, 0), stored.QuietHoursStart);
        Assert.Equal(new TimeOnly(5, 30), stored.QuietHoursEnd);
        Assert.Equal("Sylhet, Bangladesh", stored.LocationName);
        Assert.Equal(24.8949m, stored.Latitude);
        Assert.Equal(91.8687m, stored.Longitude);
        Assert.Equal(LocationSource.Preset, stored.LocationSource);
    }

    private static readonly object Loc = new { name = "Dhaka, Bangladesh", latitude = 23.8103m, longitude = 90.4125m, source = "Preset" };

    public static TheoryData<object> InvalidPreferences => new()
    {
        new { language = "en", themeMode = "Light", timeZoneId = "Asia/Dhaka", dailyTaskLimit = 3, preferredTaskDurationMinutes = 5, notificationsEnabled = false },
        new { language = "en", themeMode = "Light", timeZoneId = "Asia/Dhaka", location = new { name = "X", latitude = 91m, longitude = 0m, source = "Manual" }, dailyTaskLimit = 3, preferredTaskDurationMinutes = 5, notificationsEnabled = false },
        new { language = "en", themeMode = "Light", timeZoneId = "Asia/Dhaka", location = new { name = "", latitude = 0m, longitude = 0m, source = "Manual" }, dailyTaskLimit = 3, preferredTaskDurationMinutes = 5, notificationsEnabled = false },
        new { language = "fr", themeMode = "Light", timeZoneId = "Asia/Dhaka", location = Loc, dailyTaskLimit = 3, preferredTaskDurationMinutes = 5, notificationsEnabled = false },
        new { language = "en", themeMode = "Light", timeZoneId = "Mars/Olympus", location = Loc, dailyTaskLimit = 3, preferredTaskDurationMinutes = 5, notificationsEnabled = false },
        new { language = "en", themeMode = "Light", timeZoneId = "Bangladesh Standard Time", location = Loc, dailyTaskLimit = 3, preferredTaskDurationMinutes = 5, notificationsEnabled = false },
        new { language = "en", themeMode = "Light", timeZoneId = "Asia/Dhaka", location = Loc, dailyTaskLimit = 0, preferredTaskDurationMinutes = 5, notificationsEnabled = false },
        new { language = "en", themeMode = "Light", timeZoneId = "Asia/Dhaka", location = Loc, dailyTaskLimit = 3, preferredTaskDurationMinutes = 600, notificationsEnabled = false },
        new { language = "en", themeMode = "Light", timeZoneId = "Asia/Dhaka", location = Loc, dailyTaskLimit = 3, preferredTaskDurationMinutes = 5, notificationsEnabled = false, quietHoursStart = "22:00:00" },
        new { language = "en", themeMode = "Purple", timeZoneId = "Asia/Dhaka", location = Loc, dailyTaskLimit = 3, preferredTaskDurationMinutes = 5, notificationsEnabled = false },
    };

    [Theory]
    [MemberData(nameof(InvalidPreferences))]
    public async Task Invalid_preferences_are_rejected(object body)
    {
        var (_, auth) = await _api.RegisterAsync();

        using var response = await _api.SendAsync(HttpMethod.Put, "/api/v1/users/me/preferences", auth.AccessToken, body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var me = await _api.GetMeAsync(auth.AccessToken);
        Assert.Equal("en", me.Preferences.Language); // unchanged
    }

    [Fact]
    public async Task User_A_cannot_read_or_modify_user_B_data()
    {
        var (emailA, a) = await _api.RegisterAsync(displayName: "User A");
        var (emailB, b) = await _api.RegisterAsync(displayName: "User B");

        using var updateA = await _api.SendAsync(HttpMethod.Put, "/api/v1/users/me/profile", a.AccessToken, new { displayName = "Changed by A" });
        using var prefsA = await _api.SendAsync(HttpMethod.Put, "/api/v1/users/me/preferences", a.AccessToken, ApiClient.ValidPreferences("ar"));
        Assert.Equal(HttpStatusCode.OK, updateA.StatusCode);
        Assert.Equal(HttpStatusCode.OK, prefsA.StatusCode);

        var meA = await _api.GetMeAsync(a.AccessToken);
        var meB = await _api.GetMeAsync(b.AccessToken);

        Assert.Equal(emailA, meA.Email);
        Assert.Equal("Changed by A", meA.Profile.DisplayName);
        Assert.Equal(emailB, meB.Email);
        Assert.Equal(b.UserId, meB.UserId);
        Assert.Equal("User B", meB.Profile.DisplayName);
        Assert.Equal("en", meB.Preferences.Language);
    }

    [Fact]
    public async Task Client_supplied_user_id_is_rejected_not_trusted()
    {
        var (_, a) = await _api.RegisterAsync(displayName: "User A");
        var (_, b) = await _api.RegisterAsync(displayName: "User B");

        // User A tries to target user B by adding B's id to the body.
        using var response = await _api.SendAsync(HttpMethod.Put, "/api/v1/users/me/profile", a.AccessToken,
            new { userId = b.UserId, displayName = "Hijacked" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("User B", (await _api.GetMeAsync(b.AccessToken)).Profile.DisplayName);
        Assert.Equal("User A", (await _api.GetMeAsync(a.AccessToken)).Profile.DisplayName);
    }

    [Fact]
    public async Task Users_endpoints_require_authentication()
    {
        using var get = await _api.SendAsync(HttpMethod.Get, "/api/v1/users/me", null);
        using var profile = await _api.SendAsync(HttpMethod.Put, "/api/v1/users/me/profile", null, new { displayName = "x" });
        using var prefs = await _api.SendAsync(HttpMethod.Put, "/api/v1/users/me/preferences", null, ApiClient.ValidPreferences());

        Assert.Equal(HttpStatusCode.Unauthorized, get.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, profile.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, prefs.StatusCode);
    }

    [Fact]
    public async Task Malformed_json_returns_400_not_500()
    {
        var (_, auth) = await _api.RegisterAsync();
        using var request = new HttpRequestMessage(HttpMethod.Put, new Uri("/api/v1/users/me/profile", UriKind.Relative))
        {
            Content = new StringContent("{ not json", System.Text.Encoding.UTF8, "application/json"),
        };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", auth.AccessToken);

        using var response = await _api.Http.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Me_response_contains_no_password_or_token_data()
    {
        var (_, auth) = await _api.RegisterAsync();

        using var response = await _api.SendAsync(HttpMethod.Get, "/api/v1/users/me", auth.AccessToken);
        var json = await response.Content.ReadAsStringAsync();

        Assert.DoesNotContain("password", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("hash", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("securityStamp", json, StringComparison.OrdinalIgnoreCase);
        _ = await response.Content.ReadFromJsonAsync<MeResponse>(ApiClient.Json);
    }
}
