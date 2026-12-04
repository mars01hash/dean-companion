using System.Net;
using DeenCompanion.Domain.Users;
using DeenCompanion.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace DeenCompanion.IntegrationTests;

[Collection(ApiTestGroup.Name)]
public sealed class OnboardingTests(ApiFactory factory)
{
    private readonly ApiClient _api = new(factory.CreateClient());

    private static object Onboarding(
        decimal latitude = 22.3569m,
        decimal longitude = 91.7832m,
        string name = "Chattogram, Bangladesh",
        string source = "Preset") => new
    {
        displayName = "Amina",
        learningLevel = "Beginner",
        language = "bn",
        timeZoneId = "Asia/Dhaka",
        location = new { name, latitude, longitude, source },
        dailyTaskLimit = 2,
        preferredTaskDurationMinutes = 10,
        notificationsEnabled = false,
    };

    [Fact]
    public async Task New_user_is_not_onboarded_and_defaults_to_dhaka()
    {
        var (_, auth) = await _api.RegisterAsync();

        var me = await _api.GetMeAsync(auth.AccessToken);

        Assert.Null(me.Profile.OnboardingCompletedAtUtc);
        Assert.Equal("Dhaka, Bangladesh", me.Preferences.Location.Name);
        Assert.Equal(23.8103m, me.Preferences.Location.Latitude);
        Assert.Equal(90.4125m, me.Preferences.Location.Longitude);
        Assert.Equal(LocationSource.Default, me.Preferences.Location.Source);
        Assert.Equal("Asia/Dhaka", me.Preferences.TimeZoneId);
    }

    [Fact]
    public async Task Completing_onboarding_persists_all_answers_atomically()
    {
        var (_, auth) = await _api.RegisterAsync();

        using var response = await _api.SendAsync(HttpMethod.Put, "/api/v1/users/me/onboarding", auth.AccessToken, Onboarding());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var (profile, prefs) = await factory.WithDbAsync(async db => (
            await db.UserProfiles.AsNoTracking().SingleAsync(p => p.UserId == auth.UserId),
            await db.UserPreferences.AsNoTracking().SingleAsync(p => p.UserId == auth.UserId)));
        Assert.NotNull(profile.OnboardingCompletedAtUtc);
        Assert.Equal("Amina", profile.DisplayName);
        Assert.Equal(LearningLevel.Beginner, profile.LearningLevel);
        Assert.Equal("bn", prefs.Language);
        Assert.Equal("Chattogram, Bangladesh", prefs.LocationName);
        Assert.Equal(22.3569m, prefs.Latitude);
        Assert.Equal(91.7832m, prefs.Longitude);
        Assert.Equal(LocationSource.Preset, prefs.LocationSource);
        Assert.Equal(2, prefs.DailyTaskLimit);
        Assert.Equal(10, prefs.PreferredTaskDurationMinutes);
        Assert.False(prefs.NotificationsEnabled);
    }

    [Fact]
    public async Task Onboarding_is_idempotent_and_keeps_first_completion_time()
    {
        var (_, auth) = await _api.RegisterAsync();
        using var first = await _api.SendAsync(HttpMethod.Put, "/api/v1/users/me/onboarding", auth.AccessToken, Onboarding());
        var firstTime = (await _api.GetMeAsync(auth.AccessToken)).Profile.OnboardingCompletedAtUtc;

        using var second = await _api.SendAsync(HttpMethod.Put, "/api/v1/users/me/onboarding", auth.AccessToken,
            Onboarding(name: "Sylhet, Bangladesh", latitude: 24.8949m, longitude: 91.8687m));

        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        var me = await _api.GetMeAsync(auth.AccessToken);
        Assert.Equal(firstTime, me.Profile.OnboardingCompletedAtUtc);
        Assert.Equal("Sylhet, Bangladesh", me.Preferences.Location.Name);
    }

    [Fact]
    public async Task Equator_and_prime_meridian_coordinates_are_stored_exactly()
    {
        // Regression guard: a database default must never replace a legitimate 0.
        var (_, auth) = await _api.RegisterAsync();

        using var response = await _api.SendAsync(HttpMethod.Put, "/api/v1/users/me/onboarding", auth.AccessToken,
            Onboarding(latitude: 0m, longitude: 0m, name: "Null Island", source: "Manual"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var me = await _api.GetMeAsync(auth.AccessToken);
        Assert.Equal(0m, me.Preferences.Location.Latitude);
        Assert.Equal(0m, me.Preferences.Location.Longitude);
    }

    [Theory]
    [InlineData(91, 90)]
    [InlineData(23, 200)]
    public async Task Invalid_coordinates_are_rejected(double latitude, double longitude)
    {
        var (_, auth) = await _api.RegisterAsync();

        using var response = await _api.SendAsync(HttpMethod.Put, "/api/v1/users/me/onboarding", auth.AccessToken,
            Onboarding(latitude: (decimal)latitude, longitude: (decimal)longitude));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Null((await _api.GetMeAsync(auth.AccessToken)).Profile.OnboardingCompletedAtUtc);
    }

    [Fact]
    public async Task Onboarding_only_affects_the_caller()
    {
        var (_, a) = await _api.RegisterAsync();
        var (_, b) = await _api.RegisterAsync();

        using var response = await _api.SendAsync(HttpMethod.Put, "/api/v1/users/me/onboarding", a.AccessToken, Onboarding());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var meB = await _api.GetMeAsync(b.AccessToken);
        Assert.Null(meB.Profile.OnboardingCompletedAtUtc);
        Assert.Equal("Dhaka, Bangladesh", meB.Preferences.Location.Name);
    }

    [Fact]
    public async Task Onboarding_requires_authentication()
    {
        using var response = await _api.SendAsync(HttpMethod.Put, "/api/v1/users/me/onboarding", null, Onboarding());

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
