using DeenCompanion.Domain.Users;
using DeenCompanion.Modules.UserProfile;

namespace DeenCompanion.UnitTests;

public sealed class UpdatePreferencesValidatorTests
{
    private static readonly UpdatePreferencesRequestValidator Validator = new();

    private static UpdatePreferencesRequest Valid(
        string language = "bn",
        string timeZoneId = "Asia/Dhaka",
        int dailyTaskLimit = 3,
        int duration = 5,
        TimeOnly? quietStart = null,
        TimeOnly? quietEnd = null) =>
        new(language, ThemeMode.System, timeZoneId, Dhaka, dailyTaskLimit, duration, false, quietStart, quietEnd);

    private static readonly LocationDto Dhaka = new("Dhaka, Bangladesh", 23.8103m, 90.4125m, LocationSource.Default);

    [Fact]
    public void Accepts_defaults_for_dhaka()
    {
        Assert.True(Validator.Validate(Valid()).IsValid);
        Assert.True(Validator.Validate(Valid(quietStart: new TimeOnly(22, 0), quietEnd: new TimeOnly(5, 0))).IsValid);
    }

    [Theory]
    [InlineData("Asia/Dhaka", true)]
    [InlineData("Europe/London", true)]
    [InlineData("UTC", true)]
    [InlineData("Bangladesh Standard Time", false)] // Windows id, not IANA
    [InlineData("Mars/Olympus", false)]
    [InlineData("", false)]
    public void Time_zone_must_be_iana(string tz, bool valid)
    {
        Assert.Equal(valid, Validator.Validate(Valid(timeZoneId: tz)).IsValid);
    }

    [Theory]
    [InlineData("bn", true)]
    [InlineData("ar", true)]
    [InlineData("en", true)]
    [InlineData("fr", false)]
    [InlineData("EN", false)]
    public void Language_must_be_supported(string language, bool valid)
    {
        Assert.Equal(valid, Validator.Validate(Valid(language: language)).IsValid);
    }

    [Theory]
    [InlineData(0, 5, false)]
    [InlineData(11, 5, false)]
    [InlineData(3, 0, false)]
    [InlineData(3, 61, false)]
    [InlineData(1, 1, true)]
    [InlineData(10, 60, true)]
    public void Task_limits_are_bounded(int limit, int duration, bool valid)
    {
        Assert.Equal(valid, Validator.Validate(Valid(dailyTaskLimit: limit, duration: duration)).IsValid);
    }

    [Theory]
    [InlineData(91, 90, false)]
    [InlineData(-91, 90, false)]
    [InlineData(23.8, 181, false)]
    [InlineData(23.8, -181, false)]
    [InlineData(0, 0, true)]
    [InlineData(-90, 180, true)]
    public void Location_coordinates_are_bounded(double lat, double lon, bool valid)
    {
        var request = Valid() with { Location = new LocationDto("Somewhere", (decimal)lat, (decimal)lon, LocationSource.Manual) };
        Assert.Equal(valid, Validator.Validate(request).IsValid);
    }

    [Fact]
    public void Location_name_is_required()
    {
        var request = Valid() with { Location = Dhaka with { Name = " " } };
        Assert.False(Validator.Validate(request).IsValid);
    }

    [Fact]
    public void Quiet_hours_need_both_ends()
    {
        Assert.False(Validator.Validate(Valid(quietStart: new TimeOnly(22, 0))).IsValid);
        Assert.False(Validator.Validate(Valid(quietEnd: new TimeOnly(5, 0))).IsValid);
    }
}

public sealed class UserPreferencesDomainTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void New_preferences_use_gentle_defaults()
    {
        var prefs = new UserPreferences(Guid.NewGuid(), "xx", Now);

        Assert.Equal("en", prefs.Language); // unsupported falls back to English
        Assert.Equal("Asia/Dhaka", prefs.TimeZoneId);
        Assert.Equal(3, prefs.DailyTaskLimit);
        Assert.Equal(5, prefs.PreferredTaskDurationMinutes);
        Assert.False(prefs.NotificationsEnabled); // opt-in only
        Assert.Equal("Dhaka, Bangladesh", prefs.LocationName);
        Assert.Equal(23.8103m, prefs.Latitude);
        Assert.Equal(90.4125m, prefs.Longitude);
        Assert.Equal(LocationSource.Default, prefs.LocationSource);
    }

    [Fact]
    public void SetLocation_validates_and_rounds_coordinates()
    {
        var prefs = new UserPreferences(Guid.NewGuid(), "bn", Now);

        prefs.SetLocation(" Sylhet ", 24.89491234m, 91.86871234m, LocationSource.Preset, Now);

        Assert.Equal("Sylhet", prefs.LocationName);
        Assert.Equal(24.894912m, prefs.Latitude);
        Assert.Equal(91.868712m, prefs.Longitude);
        Assert.Throws<ArgumentOutOfRangeException>(() => prefs.SetLocation("x", 95m, 0m, LocationSource.Manual, Now));
        Assert.Throws<ArgumentException>(() => prefs.SetLocation("", 0m, 0m, LocationSource.Manual, Now));
    }

    [Fact]
    public void Onboarding_completion_keeps_first_time()
    {
        var profile = new Domain.Users.UserProfile(Guid.NewGuid(), null, Now);

        profile.CompleteOnboarding(Now);
        profile.CompleteOnboarding(Now.AddDays(1));

        Assert.Equal(Now, profile.OnboardingCompletedAtUtc);
    }

    [Fact]
    public void Update_enforces_invariants_even_without_validator()
    {
        var prefs = new UserPreferences(Guid.NewGuid(), "bn", Now);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            prefs.Update("fr", ThemeMode.Dark, "Asia/Dhaka", 3, 5, false, null, null, Now));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            prefs.Update("bn", ThemeMode.Dark, "Asia/Dhaka", 50, 5, false, null, null, Now));
        Assert.Throws<ArgumentException>(() =>
            prefs.Update("bn", ThemeMode.Dark, "Asia/Dhaka", 3, 5, false, new TimeOnly(22, 0), null, Now));
    }

    [Fact]
    public void Profile_trims_display_name_and_clears_blank()
    {
        var profile = new Domain.Users.UserProfile(Guid.NewGuid(), "x", Now);

        profile.Update("  Amina  ", LearningLevel.Beginner, Now);
        Assert.Equal("Amina", profile.DisplayName);

        profile.Update("   ", null, Now);
        Assert.Null(profile.DisplayName);
    }
}
