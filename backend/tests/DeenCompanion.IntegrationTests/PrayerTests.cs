using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DeenCompanion.Domain.Prayer;
using DeenCompanion.IntegrationTests.Infrastructure;
using DeenCompanion.Modules.Prayer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DeenCompanion.IntegrationTests;

[Collection(ApiTestGroup.Name)]
public sealed class PrayerTests(ApiFactory factory)
{
    private readonly ApiClient _api = new(factory.CreateClient());

    private static DateOnly DhakaToday => UserCalendar.Today("Asia/Dhaka", DateTimeOffset.UtcNow);

    private static object Config(string method = "Karachi", string asr = "Hanafi", int fajr = 0, string rule = "Automatic") => new
    {
        method,
        asrMethod = asr,
        highLatitudeRule = rule,
        adjustments = new { fajr, sunrise = 0, dhuhr = 0, asr = 0, maghrib = 0, isha = 0 },
    };

    /// <summary>Plausible Dhaka times for <paramref name="date"/> (UTC+6), with the inputs of Config().</summary>
    private static object Times(DateOnly date, int version = 1, double latitude = 23.8103, double hourShift = 0)
    {
        var midnightUtc = new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero).AddHours(-6 + hourShift);
        return new
        {
            fajrUtc = midnightUtc.AddHours(5.1),
            sunriseUtc = midnightUtc.AddHours(6.4),
            dhuhrUtc = midnightUtc.AddHours(11.85),
            asrUtc = midnightUtc.AddHours(15.7),
            maghribUtc = midnightUtc.AddHours(17.2),
            ishaUtc = midnightUtc.AddHours(18.55),
            configurationVersion = version,
            method = "Karachi",
            asrMethod = "Hanafi",
            appliedHighLatitudeRule = "MiddleOfTheNight",
            adjustments = new { fajr = 0, sunrise = 0, dhuhr = 0, asr = 0, maghrib = 0, isha = 0 },
            latitude,
            longitude = 90.4125,
            timeZoneId = "Asia/Dhaka",
            engine = "adhan-js 4.4.6",
            generatedAtUtc = DateTimeOffset.UtcNow,
        };
    }

    private async Task<string> ConfiguredUserAsync()
    {
        var (_, auth) = await _api.RegisterAsync();
        using var response = await _api.SendAsync(HttpMethod.Put, "/api/v1/prayer/configuration", auth.AccessToken, Config());
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return auth.AccessToken;
    }

    private async Task<PrayerLogDto> CreateLogAsync(string token, DateOnly date, string prayer, string status = "Completed")
    {
        using var response = await _api.SendAsync(HttpMethod.Post, "/api/v1/prayer/logs", token, new { localDate = date, prayer, status });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<PrayerLogDto>(ApiClient.Json))!;
    }

    // ---------- configuration ----------

    [Fact]
    public async Task There_is_no_default_configuration()
    {
        var (_, auth) = await _api.RegisterAsync();

        using var config = await _api.SendAsync(HttpMethod.Get, "/api/v1/prayer/configuration", auth.AccessToken);
        using var times = await _api.SendAsync(HttpMethod.Put, $"/api/v1/prayer/times/{DhakaToday:yyyy-MM-dd}", auth.AccessToken, Times(DhakaToday));

        Assert.Equal(HttpStatusCode.NotFound, config.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, times.StatusCode);
    }

    [Fact]
    public async Task Configuration_is_saved_with_location_and_versioned_on_change()
    {
        var (_, auth) = await _api.RegisterAsync();

        using var first = await _api.SendAsync(HttpMethod.Put, "/api/v1/prayer/configuration", auth.AccessToken, Config());
        using var same = await _api.SendAsync(HttpMethod.Put, "/api/v1/prayer/configuration", auth.AccessToken, Config());
        using var changed = await _api.SendAsync(HttpMethod.Put, "/api/v1/prayer/configuration", auth.AccessToken,
            Config(method: "MuslimWorldLeague", asr: "Standard", fajr: 2, rule: "TwilightAngle"));

        var v1 = (await first.Content.ReadFromJsonAsync<PrayerConfigurationDto>(ApiClient.Json))!;
        var v1Again = (await same.Content.ReadFromJsonAsync<PrayerConfigurationDto>(ApiClient.Json))!;
        var v2 = (await changed.Content.ReadFromJsonAsync<PrayerConfigurationDto>(ApiClient.Json))!;
        Assert.Equal(1, v1.Version);
        Assert.Equal(CalculationMethod.Karachi, v1.Method);
        Assert.Equal(AsrMethod.Hanafi, v1.AsrMethod);
        Assert.Equal("Asia/Dhaka", v1.Location.TimeZoneId);
        Assert.Equal(23.8103m, v1.Location.Latitude);
        Assert.Equal(1, v1Again.Version);
        Assert.Equal(2, v2.Version);
        Assert.Equal(HighLatitudeRule.TwilightAngle, v2.HighLatitudeRule);
        Assert.Equal(2, v2.Adjustments.Fajr);
    }

    [Theory]
    [InlineData("Karachi", "Hanafi", 31, "Automatic")]
    [InlineData("Karachi", "Shafi", 0, "Automatic")]
    [InlineData("Invented", "Hanafi", 0, "Automatic")]
    [InlineData("Karachi", "Hanafi", 0, "Sometimes")]
    public async Task Invalid_configuration_is_rejected(string method, string asr, int fajr, string rule)
    {
        var (_, auth) = await _api.RegisterAsync();

        using var response = await _api.SendAsync(HttpMethod.Put, "/api/v1/prayer/configuration", auth.AccessToken, Config(method, asr, fajr, rule));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // ---------- times ----------

    [Fact]
    public async Task Times_are_stored_with_their_calculation_inputs()
    {
        var token = await ConfiguredUserAsync();
        var date = DhakaToday;

        using var put = await _api.SendAsync(HttpMethod.Put, $"/api/v1/prayer/times/{date:yyyy-MM-dd}", token, Times(date));
        using var get = await _api.SendAsync(HttpMethod.Get, $"/api/v1/prayer/times?from={date:yyyy-MM-dd}&to={date:yyyy-MM-dd}", token);

        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        var stored = Assert.Single((await get.Content.ReadFromJsonAsync<List<PrayerTimesDto>>(ApiClient.Json))!);
        Assert.Equal(date, stored.LocalDate);
        Assert.Equal(CalculationMethod.Karachi, stored.Method);
        Assert.Equal(AsrMethod.Hanafi, stored.AsrMethod);
        Assert.Equal(HighLatitudeRule.MiddleOfTheNight, stored.HighLatitudeRule);
        Assert.Equal(1, stored.ConfigurationVersion);
        Assert.Equal("adhan-js 4.4.6", stored.Engine);
        Assert.Equal("Asia/Dhaka", stored.TimeZoneId);
        Assert.True(stored.FajrUtc < stored.IshaUtc);
    }

    [Fact]
    public async Task Recomputing_a_date_replaces_the_row_instead_of_duplicating()
    {
        var token = await ConfiguredUserAsync();
        var date = DhakaToday;

        using var a = await _api.SendAsync(HttpMethod.Put, $"/api/v1/prayer/times/{date:yyyy-MM-dd}", token, Times(date));
        using var b = await _api.SendAsync(HttpMethod.Put, $"/api/v1/prayer/times/{date:yyyy-MM-dd}", token, Times(date, hourShift: 0.01));

        Assert.Equal(HttpStatusCode.OK, b.StatusCode);
        var userId = (await _api.GetMeAsync(token)).UserId;
        Assert.Equal(1, await factory.WithDbAsync(db => db.PrayerTimes.CountAsync(t => t.UserId == userId && t.LocalDate == date)));
    }

    [Fact]
    public async Task Times_calculated_with_outdated_settings_are_rejected()
    {
        var token = await ConfiguredUserAsync();
        var date = DhakaToday;
        using var change = await _api.SendAsync(HttpMethod.Put, "/api/v1/prayer/configuration", token, Config(fajr: 1));

        using var oldVersion = await _api.SendAsync(HttpMethod.Put, $"/api/v1/prayer/times/{date:yyyy-MM-dd}", token, Times(date, version: 1));
        using var otherPlace = await _api.SendAsync(HttpMethod.Put, $"/api/v1/prayer/times/{date:yyyy-MM-dd}", token, Times(date, version: 2, latitude: 22.3569));

        Assert.Equal(HttpStatusCode.Conflict, oldVersion.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, otherPlace.StatusCode);
    }

    [Fact]
    public async Task Times_must_belong_to_the_requested_local_date_and_be_in_order()
    {
        var token = await ConfiguredUserAsync();
        var date = DhakaToday;

        using var wrongDay = await _api.SendAsync(HttpMethod.Put, $"/api/v1/prayer/times/{date.AddDays(-1):yyyy-MM-dd}", token, Times(date));
        using var badOrder = await _api.SendAsync(HttpMethod.Put, $"/api/v1/prayer/times/{date:yyyy-MM-dd}", token,
            new Dictionary<string, object?>(JsonSerializer.Deserialize<Dictionary<string, object?>>(JsonSerializer.Serialize(Times(date)))!)
            {
                ["ishaUtc"] = DateTimeOffset.UtcNow.AddDays(-3),
            });

        Assert.Equal(HttpStatusCode.BadRequest, wrongDay.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, badOrder.StatusCode);
    }

    // ---------- logs ----------

    [Fact]
    public async Task All_five_prayers_can_be_tracked_and_updated()
    {
        var token = await ConfiguredUserAsync();
        var today = DhakaToday;
        var logs = new List<PrayerLogDto>();
        foreach (var prayer in new[] { "Fajr", "Dhuhr", "Asr", "Maghrib", "Isha" })
        {
            logs.Add(await CreateLogAsync(token, today, prayer));
        }

        using var update = await _api.SendAsync(HttpMethod.Put, $"/api/v1/prayer/logs/{logs[0].Id}", token, new { status = "CompletedLate" });
        using var list = await _api.SendAsync(HttpMethod.Get, $"/api/v1/prayer/logs?from={today:yyyy-MM-dd}&to={today:yyyy-MM-dd}", token);

        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var all = (await list.Content.ReadFromJsonAsync<List<PrayerLogDto>>(ApiClient.Json))!;
        Assert.Equal(5, all.Count);
        Assert.All(all, l => Assert.Equal(PrayerLogSource.SelfReported, l.Source));
        Assert.Equal(PrayerStatus.CompletedLate, all.Single(l => l.Prayer == DailyPrayer.Fajr).Status);
    }

    [Fact]
    public async Task Duplicate_daily_prayer_records_are_prevented()
    {
        var token = await ConfiguredUserAsync();
        var first = await CreateLogAsync(token, DhakaToday, "Maghrib");

        using var duplicate = await _api.SendAsync(HttpMethod.Post, "/api/v1/prayer/logs", token,
            new { localDate = DhakaToday, prayer = "Maghrib", status = "Missed" });

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        var problem = await duplicate.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(first.Id.ToString(), problem.GetProperty("existingId").GetString());
    }

    [Fact]
    public async Task Concurrent_duplicate_creates_store_exactly_one_record()
    {
        var token = await ConfiguredUserAsync();
        var date = DhakaToday.AddDays(-1);

        var responses = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ =>
            _api.SendAsync(HttpMethod.Post, "/api/v1/prayer/logs", token, new { localDate = date, prayer = "Isha", status = "Completed" })));

        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.All(responses.Where(r => r.StatusCode != HttpStatusCode.Created), r => Assert.Equal(HttpStatusCode.Conflict, r.StatusCode));
        foreach (var r in responses)
        {
            r.Dispose();
        }
    }

    [Fact]
    public async Task Future_days_in_the_users_time_zone_cannot_be_logged()
    {
        var token = await ConfiguredUserAsync();

        using var tomorrow = await _api.SendAsync(HttpMethod.Post, "/api/v1/prayer/logs", token,
            new { localDate = DhakaToday.AddDays(1), prayer = "Fajr", status = "Completed" });
        using var tooOld = await _api.SendAsync(HttpMethod.Post, "/api/v1/prayer/logs", token,
            new { localDate = DhakaToday.AddDays(-401), prayer = "Fajr", status = "Completed" });

        Assert.Equal(HttpStatusCode.BadRequest, tomorrow.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, tooOld.StatusCode);
    }

    [Fact]
    public async Task Users_cannot_read_or_change_each_others_logs()
    {
        var tokenA = await ConfiguredUserAsync();
        var tokenB = await ConfiguredUserAsync();
        var logA = await CreateLogAsync(tokenA, DhakaToday, "Asr");

        using var bUpdates = await _api.SendAsync(HttpMethod.Put, $"/api/v1/prayer/logs/{logA.Id}", tokenB, new { status = "Missed" });
        using var bList = await _api.SendAsync(HttpMethod.Get, $"/api/v1/prayer/logs?from={DhakaToday:yyyy-MM-dd}&to={DhakaToday:yyyy-MM-dd}", tokenB);
        using var aList = await _api.SendAsync(HttpMethod.Get, $"/api/v1/prayer/logs?from={DhakaToday:yyyy-MM-dd}&to={DhakaToday:yyyy-MM-dd}", tokenA);

        Assert.Equal(HttpStatusCode.NotFound, bUpdates.StatusCode);
        Assert.Empty((await bList.Content.ReadFromJsonAsync<List<PrayerLogDto>>(ApiClient.Json))!);
        Assert.Equal(PrayerStatus.Completed, Assert.Single((await aList.Content.ReadFromJsonAsync<List<PrayerLogDto>>(ApiClient.Json))!).Status);
    }

    [Fact]
    public async Task Prayer_endpoints_require_authentication()
    {
        using var config = await _api.SendAsync(HttpMethod.Get, "/api/v1/prayer/configuration", null);
        using var logs = await _api.SendAsync(HttpMethod.Get, "/api/v1/prayer/logs?from=2026-12-01&to=2026-12-02", null);

        Assert.Equal(HttpStatusCode.Unauthorized, config.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, logs.StatusCode);
    }

    [Fact]
    public async Task Range_queries_are_bounded()
    {
        var token = await ConfiguredUserAsync();

        using var tooLong = await _api.SendAsync(HttpMethod.Get, "/api/v1/prayer/logs?from=2026-01-01&to=2026-12-31", token);
        using var reversed = await _api.SendAsync(HttpMethod.Get, "/api/v1/prayer/times?from=2026-12-05&to=2026-12-01", token);

        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, reversed.StatusCode);
    }

    // ---------- monthly history ----------

    [Fact]
    public async Task Monthly_summary_lists_every_day_and_counts_only_elapsed_days()
    {
        var token = await ConfiguredUserAsync();
        var today = DhakaToday;
        await CreateLogAsync(token, today, "Fajr", "Completed");
        await CreateLogAsync(token, today, "Dhuhr", "Excused");

        using var response = await _api.SendAsync(HttpMethod.Get, $"/api/v1/prayer/monthly-summary?year={today.Year}&month={today.Month}", token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var summary = (await response.Content.ReadFromJsonAsync<MonthlySummaryDto>(ApiClient.Json))!;
        Assert.Equal(DateTime.DaysInMonth(today.Year, today.Month), summary.Days.Count);
        Assert.Equal(PrayerLogSource.SelfReported, summary.Source);
        var day = summary.Days.Single(d => d.LocalDate == today);
        Assert.Equal(PrayerStatus.Completed, day.Statuses[DailyPrayer.Fajr]);
        Assert.Equal(PrayerStatus.Excused, day.Statuses[DailyPrayer.Dhuhr]);
        Assert.Equal(PrayerStatus.NotMarked, day.Statuses[DailyPrayer.Isha]);
        Assert.Equal(1, summary.Totals[PrayerStatus.Completed]);
        Assert.Equal(1, summary.Totals[PrayerStatus.Excused]);
        Assert.Equal((today.Day * 5) - 2, summary.Totals[PrayerStatus.NotMarked]); // future days excluded
    }

    [Fact]
    public async Task Monthly_summary_validates_month()
    {
        var token = await ConfiguredUserAsync();

        using var response = await _api.SendAsync(HttpMethod.Get, "/api/v1/prayer/monthly-summary?year=2026&month=13", token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.NotNull(await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(ApiClient.Json));
    }
}
