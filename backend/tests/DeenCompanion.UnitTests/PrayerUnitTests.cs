using System.Globalization;
using DeenCompanion.Domain.Prayer;
using DeenCompanion.Domain.Users;
using DeenCompanion.Modules.Prayer;

namespace DeenCompanion.UnitTests;

public sealed class UserCalendarTests
{
    [Theory]
    // Asia/Dhaka is UTC+6 with no daylight saving: the local day changes at 18:00 UTC.
    [InlineData("2026-12-04T17:59:59Z", "2026-12-04")]
    [InlineData("2026-12-04T18:00:00Z", "2026-12-05")]
    [InlineData("2026-12-04T00:00:00Z", "2026-12-04")]
    [InlineData("2026-12-31T18:30:00Z", "2027-01-01")] // new year arrives in Dhaka first
    [InlineData("2028-02-28T18:00:00Z", "2028-02-29")] // leap day
    public void Dhaka_local_date_boundaries(string utc, string expected)
    {
        Assert.Equal(DateOnly.Parse(expected, CultureInfo.InvariantCulture), UserCalendar.Today("Asia/Dhaka", DateTimeOffset.Parse(utc, CultureInfo.InvariantCulture)));
    }

    [Theory]
    // Europe/London switches to BST on 2026-03-29 at 01:00 UTC.
    [InlineData("2026-03-28T23:30:00Z", "2026-03-28")]
    [InlineData("2026-06-30T23:30:00Z", "2026-07-01")] // BST: UTC+1
    public void Daylight_saving_zones_are_handled(string utc, string expected)
    {
        Assert.Equal(DateOnly.Parse(expected, CultureInfo.InvariantCulture), UserCalendar.Today("Europe/London", DateTimeOffset.Parse(utc, CultureInfo.InvariantCulture)));
    }
}

public sealed class PrayerConfigurationTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);

    private static PrayerSettings Settings(CalculationMethod method = CalculationMethod.Karachi, int fajr = 0) =>
        new(method, AsrMethod.Hanafi, HighLatitudeRule.Automatic, PrayerAdjustments.None with { Fajr = fajr });

    [Fact]
    public void Version_increments_only_when_a_setting_changes()
    {
        var config = new PrayerConfiguration(Guid.NewGuid(), Settings(), Now);
        Assert.Equal(1, config.Version);

        Assert.False(config.Update(Settings(), Now));
        Assert.Equal(1, config.Version);

        Assert.True(config.Update(Settings(fajr: 2), Now));
        Assert.Equal(2, config.Version);

        Assert.True(config.Update(Settings(CalculationMethod.MuslimWorldLeague, 2), Now));
        Assert.Equal(3, config.Version);
    }

    [Theory]
    [InlineData(31)]
    [InlineData(-31)]
    public void Adjustments_are_limited_to_30_minutes(int minutes)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new PrayerConfiguration(Guid.NewGuid(), Settings(fajr: minutes), Now));
    }

    [Fact]
    public void Unknown_method_is_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new PrayerConfiguration(Guid.NewGuid(), Settings((CalculationMethod)99), Now));
    }
}

public sealed class PrayerLogTests
{
    [Fact]
    public void Logs_are_always_self_reported()
    {
        var log = new PrayerLog(Guid.NewGuid(), new DateOnly(2026, 12, 4), DailyPrayer.Fajr, PrayerStatus.Completed, DateTimeOffset.UtcNow);

        Assert.Equal(PrayerLogSource.SelfReported, log.Source);
    }

    [Fact]
    public void Invalid_status_is_rejected()
    {
        var log = new PrayerLog(Guid.NewGuid(), new DateOnly(2026, 12, 4), DailyPrayer.Isha, PrayerStatus.NotMarked, DateTimeOffset.UtcNow);

        Assert.Throws<ArgumentOutOfRangeException>(() => log.SetStatus((PrayerStatus)42, DateTimeOffset.UtcNow));
    }
}

public sealed class SubmittedTimesTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);

    internal static SubmitPrayerTimesRequest ValidRequest(int version = 1, decimal latitude = 23.8103m) => new(
        FajrUtc: new DateTimeOffset(2026, 12, 3, 23, 6, 0, TimeSpan.Zero),
        SunriseUtc: new DateTimeOffset(2026, 12, 4, 0, 26, 0, TimeSpan.Zero),
        DhuhrUtc: new DateTimeOffset(2026, 12, 4, 5, 52, 0, TimeSpan.Zero),
        AsrUtc: new DateTimeOffset(2026, 12, 4, 9, 44, 0, TimeSpan.Zero),
        MaghribUtc: new DateTimeOffset(2026, 12, 4, 11, 13, 0, TimeSpan.Zero),
        IshaUtc: new DateTimeOffset(2026, 12, 4, 12, 33, 0, TimeSpan.Zero),
        ConfigurationVersion: version,
        Method: CalculationMethod.Karachi,
        AsrMethod: AsrMethod.Hanafi,
        AppliedHighLatitudeRule: HighLatitudeRule.MiddleOfTheNight,
        Adjustments: new PrayerAdjustmentsDto(0, 0, 0, 0, 0, 0),
        Latitude: latitude,
        Longitude: 90.4125m,
        TimeZoneId: "Asia/Dhaka",
        Engine: "adhan-js 4.4.6",
        GeneratedAtUtc: Now);

    private static (PrayerConfiguration, UserPreferences) Current()
    {
        var userId = Guid.NewGuid();
        var config = new PrayerConfiguration(
            userId,
            new PrayerSettings(CalculationMethod.Karachi, AsrMethod.Hanafi, HighLatitudeRule.Automatic, PrayerAdjustments.None),
            Now);
        return (config, new UserPreferences(userId, "bn", Now));
    }

    [Fact]
    public void Matching_inputs_are_accepted()
    {
        var (config, prefs) = Current();

        Assert.Null(PrayerEndpoints.StaleReason(ValidRequest(), config, prefs));
    }

    [Fact]
    public void Outdated_version_location_or_method_is_stale()
    {
        var (config, prefs) = Current();

        Assert.NotNull(PrayerEndpoints.StaleReason(ValidRequest(version: 2), config, prefs));
        Assert.NotNull(PrayerEndpoints.StaleReason(ValidRequest(latitude: 24.8949m), config, prefs));
        Assert.NotNull(PrayerEndpoints.StaleReason(ValidRequest() with { Method = CalculationMethod.Egyptian }, config, prefs));
        Assert.NotNull(PrayerEndpoints.StaleReason(ValidRequest() with { TimeZoneId = "Asia/Kolkata" }, config, prefs));
    }

    [Fact]
    public void Validator_requires_chronological_order_and_an_applied_rule()
    {
        var validator = new SubmitPrayerTimesRequestValidator();
        var valid = ValidRequest();

        Assert.True(validator.Validate(valid).IsValid);
        Assert.False(validator.Validate(valid with { AsrUtc = valid.DhuhrUtc }).IsValid);
        Assert.False(validator.Validate(valid with { IshaUtc = valid.FajrUtc }).IsValid);
        Assert.False(validator.Validate(valid with { AppliedHighLatitudeRule = HighLatitudeRule.Automatic }).IsValid);
    }
}
