using DeenCompanion.Application.Common;
using DeenCompanion.Application.Common.Http;
using DeenCompanion.Domain.Prayer;
using DeenCompanion.Domain.Users;
using DeenCompanion.Infrastructure.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DeenCompanion.Modules.Prayer;

public static class PrayerEndpoints
{
    /// <summary>Maximum span for range queries (logs, times).</summary>
    public const int MaxRangeDays = 62;

    /// <summary>How far back a prayer can be logged.</summary>
    public const int MaxLogAgeDays = 400;

    public static RouteGroupBuilder MapPrayerEndpoints(this RouteGroupBuilder v1)
    {
        ArgumentNullException.ThrowIfNull(v1);
        var prayer = v1.MapGroup("/prayer").WithTags("Prayer").RequireAuthorization();

        prayer.MapGet("/configuration", GetConfigurationAsync)
            .WithName("GetPrayerConfiguration")
            .WithSummary("Current calculation settings (404 until the user has chosen a method)")
            .Produces<PrayerConfigurationDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        prayer.MapPut("/configuration", UpdateConfigurationAsync)
            .WithName("UpdatePrayerConfiguration")
            .WithSummary("Choose or change the calculation method, Asr method, high-latitude rule and adjustments")
            .WithValidation<UpdatePrayerConfigurationRequest>()
            .Produces<PrayerConfigurationDto>();

        prayer.MapGet("/times", GetTimesAsync)
            .WithName("GetPrayerTimes")
            .WithSummary("Stored prayer times with their calculation inputs for a date range (max 62 days)")
            .Produces<IReadOnlyList<PrayerTimesDto>>()
            .ProducesValidationProblem();

        prayer.MapPut("/times/{date}", SubmitTimesAsync)
            .WithName("SubmitPrayerTimes")
            .WithSummary("Store times generated on the device for a local date (inputs must match the current configuration)")
            .WithValidation<SubmitPrayerTimesRequest>()
            .Produces<PrayerTimesDto>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        prayer.MapGet("/logs", GetLogsAsync)
            .WithName("GetPrayerLogs")
            .WithSummary("Self-reported prayer logs for a date range (max 62 days)")
            .Produces<IReadOnlyList<PrayerLogDto>>()
            .ProducesValidationProblem();

        prayer.MapPost("/logs", CreateLogAsync)
            .WithName("CreatePrayerLog")
            .WithSummary("Record a prayer status for a local date (one record per prayer per day)")
            .WithValidation<CreatePrayerLogRequest>()
            .Produces<PrayerLogDto>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status409Conflict);

        prayer.MapPut("/logs/{id:guid}", UpdateLogAsync)
            .WithName("UpdatePrayerLog")
            .WithSummary("Change the status of an existing prayer log")
            .WithValidation<UpdatePrayerLogRequest>()
            .Produces<PrayerLogDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        prayer.MapGet("/monthly-summary", GetMonthlySummaryAsync)
            .WithName("GetPrayerMonthlySummary")
            .WithSummary("Per-day statuses and factual totals for one month (self-reported, not a score)")
            .Produces<MonthlySummaryDto>()
            .ProducesValidationProblem();

        return v1;
    }

    // ---------- Configuration ----------

    internal static async Task<IResult> GetConfigurationAsync(ICurrentUser user, AppDbContext db, CancellationToken ct)
    {
        var config = await db.PrayerConfigurations.AsNoTracking().SingleOrDefaultAsync(c => c.UserId == user.UserId, ct);
        var prefs = await db.UserPreferences.AsNoTracking().SingleAsync(p => p.UserId == user.UserId, ct);
        return config is null
            ? Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Prayer times are not configured yet. Choose a calculation method.")
            : Results.Ok(ToDto(config, prefs));
    }

    internal static async Task<IResult> UpdateConfigurationAsync(
        UpdatePrayerConfigurationRequest request, ICurrentUser user, AppDbContext db, IClock clock, CancellationToken ct)
    {
        var settings = new PrayerSettings(request.Method, request.AsrMethod, request.HighLatitudeRule, ToDomain(request.Adjustments));
        var config = await db.PrayerConfigurations.SingleOrDefaultAsync(c => c.UserId == user.UserId, ct);
        if (config is null)
        {
            config = new PrayerConfiguration(user.UserId, settings, clock.UtcNow);
            db.PrayerConfigurations.Add(config);
        }
        else
        {
            config.Update(settings, clock.UtcNow);
        }

        await db.SaveChangesAsync(ct);
        var prefs = await db.UserPreferences.AsNoTracking().SingleAsync(p => p.UserId == user.UserId, ct);
        return Results.Ok(ToDto(config, prefs));
    }

    // ---------- Times ----------

    internal static async Task<IResult> GetTimesAsync(DateOnly from, DateOnly to, ICurrentUser user, AppDbContext db, CancellationToken ct)
    {
        if (RangeError(from, to) is { } error)
        {
            return error;
        }

        var rows = await db.PrayerTimes.AsNoTracking()
            .Where(t => t.UserId == user.UserId && t.LocalDate >= from && t.LocalDate <= to)
            .OrderBy(t => t.LocalDate)
            .ToListAsync(ct);
        return Results.Ok(rows.Select(ToDto).ToList());
    }

    internal static async Task<IResult> SubmitTimesAsync(
        DateOnly date, SubmitPrayerTimesRequest request, ICurrentUser user, AppDbContext db, IClock clock, CancellationToken ct)
    {
        var config = await db.PrayerConfigurations.AsNoTracking().SingleOrDefaultAsync(c => c.UserId == user.UserId, ct);
        if (config is null)
        {
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Prayer times are not configured yet.");
        }

        var prefs = await db.UserPreferences.AsNoTracking().SingleAsync(p => p.UserId == user.UserId, ct);
        if (StaleReason(request, config, prefs) is { } reason)
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "These times were calculated with outdated settings.", detail: reason);
        }

        var today = UserCalendar.Today(prefs.TimeZoneId, clock.UtcNow);
        if (Math.Abs(date.DayNumber - today.DayNumber) > MaxLogAgeDays
            || UserCalendar.LocalDateOf(request.DhuhrUtc, prefs.TimeZoneId) != date)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["date"] = ["The times do not belong to this local date."],
            });
        }

        var data = new PrayerTimesData(
            request.FajrUtc, request.SunriseUtc, request.DhuhrUtc, request.AsrUtc, request.MaghribUtc, request.IshaUtc,
            new PrayerSettings(request.Method, request.AsrMethod, request.AppliedHighLatitudeRule, ToDomain(request.Adjustments)),
            request.Latitude, request.Longitude, request.TimeZoneId, request.ConfigurationVersion, request.Engine, request.GeneratedAtUtc);

        var existing = await db.PrayerTimes.SingleOrDefaultAsync(t => t.UserId == user.UserId && t.LocalDate == date, ct);
        if (existing is null)
        {
            existing = new PrayerTimesRecord(user.UserId, date, data, clock.UtcNow);
            db.PrayerTimes.Add(existing);
        }
        else
        {
            existing.Replace(data, clock.UtcNow);
        }

        await db.SaveChangesAsync(ct);
        return Results.Ok(ToDto(existing));
    }

    // ---------- Logs ----------

    internal static async Task<IResult> GetLogsAsync(DateOnly from, DateOnly to, ICurrentUser user, AppDbContext db, CancellationToken ct)
    {
        if (RangeError(from, to) is { } error)
        {
            return error;
        }

        var logs = await db.PrayerLogs.AsNoTracking()
            .Where(l => l.UserId == user.UserId && l.LocalDate >= from && l.LocalDate <= to)
            .OrderBy(l => l.LocalDate).ThenBy(l => l.Prayer)
            .ToListAsync(ct);
        return Results.Ok(logs.Select(ToDto).ToList());
    }

    internal static async Task<IResult> CreateLogAsync(
        CreatePrayerLogRequest request, ICurrentUser user, AppDbContext db, IClock clock, CancellationToken ct)
    {
        var prefs = await db.UserPreferences.AsNoTracking().SingleAsync(p => p.UserId == user.UserId, ct);
        if (LogDateError(request.LocalDate, prefs.TimeZoneId, clock.UtcNow) is { } error)
        {
            return error;
        }

        var existingId = await db.PrayerLogs
            .Where(l => l.UserId == user.UserId && l.LocalDate == request.LocalDate && l.Prayer == request.Prayer)
            .Select(l => (Guid?)l.Id)
            .SingleOrDefaultAsync(ct);
        if (existingId is { } id)
        {
            return DuplicateLog(id);
        }

        var log = new PrayerLog(user.UserId, request.LocalDate, request.Prayer, request.Status, clock.UtcNow);
        db.PrayerLogs.Add(log);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Lost a race with a concurrent create: the unique index rejected the duplicate.
            db.ChangeTracker.Clear();
            var winner = await db.PrayerLogs.AsNoTracking()
                .Where(l => l.UserId == user.UserId && l.LocalDate == request.LocalDate && l.Prayer == request.Prayer)
                .Select(l => l.Id)
                .SingleAsync(ct);
            return DuplicateLog(winner);
        }

        return Results.Created($"/api/v1/prayer/logs/{log.Id}", ToDto(log));
    }

    internal static async Task<IResult> UpdateLogAsync(
        Guid id, UpdatePrayerLogRequest request, ICurrentUser user, AppDbContext db, IClock clock, CancellationToken ct)
    {
        // Filtering by the caller's id means another user's log is indistinguishable from a missing one.
        var log = await db.PrayerLogs.SingleOrDefaultAsync(l => l.Id == id && l.UserId == user.UserId, ct);
        if (log is null)
        {
            return Results.NotFound();
        }

        log.SetStatus(request.Status, clock.UtcNow);
        await db.SaveChangesAsync(ct);
        return Results.Ok(ToDto(log));
    }

    internal static async Task<IResult> GetMonthlySummaryAsync(
        int year, int month, ICurrentUser user, AppDbContext db, IClock clock, CancellationToken ct)
    {
        if (year is < 2000 or > 2100 || month is < 1 or > 12)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["month"] = ["Invalid year or month."] });
        }

        var first = new DateOnly(year, month, 1);
        var last = first.AddMonths(1).AddDays(-1);
        var prefs = await db.UserPreferences.AsNoTracking().SingleAsync(p => p.UserId == user.UserId, ct);
        var today = UserCalendar.Today(prefs.TimeZoneId, clock.UtcNow);

        var logs = await db.PrayerLogs.AsNoTracking()
            .Where(l => l.UserId == user.UserId && l.LocalDate >= first && l.LocalDate <= last)
            .ToListAsync(ct);
        var byDay = logs.ToLookup(l => l.LocalDate);

        var days = new List<PrayerDaySummaryDto>();
        for (var day = first; day <= last; day = day.AddDays(1))
        {
            var statuses = Enum.GetValues<DailyPrayer>().ToDictionary(
                p => p,
                p => byDay[day].FirstOrDefault(l => l.Prayer == p)?.Status ?? PrayerStatus.NotMarked);
            days.Add(new PrayerDaySummaryDto(day, statuses));
        }

        // Only days that have started are counted, so future days never appear as "not marked".
        var elapsed = days.Where(d => d.LocalDate <= today).ToList();
        var totals = Enum.GetValues<PrayerStatus>().ToDictionary(
            s => s,
            s => elapsed.Sum(d => d.Statuses.Values.Count(v => v == s)));

        return Results.Ok(new MonthlySummaryDto(year, month, days, totals, PrayerLogSource.SelfReported));
    }

    // ---------- Helpers ----------

    private static IResult? RangeError(DateOnly from, DateOnly to)
    {
        if (to < from || to.DayNumber - from.DayNumber >= MaxRangeDays)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["range"] = [$"'to' must be on or after 'from' and the range at most {MaxRangeDays} days."],
            });
        }

        return null;
    }

    private static IResult? LogDateError(DateOnly date, string timeZoneId, DateTimeOffset utcNow)
    {
        var today = UserCalendar.Today(timeZoneId, utcNow);
        if (date > today)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["localDate"] = ["Prayers cannot be logged for a future day."],
            });
        }

        if (today.DayNumber - date.DayNumber > MaxLogAgeDays)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["localDate"] = [$"Prayers can be logged for the last {MaxLogAgeDays} days."],
            });
        }

        return null;
    }

    private static IResult DuplicateLog(Guid existingId) =>
        Results.Problem(
            statusCode: StatusCodes.Status409Conflict,
            title: "This prayer is already recorded for that day. Update the existing record instead.",
            extensions: new Dictionary<string, object?> { ["existingId"] = existingId });

    /// <summary>Returns why submitted inputs differ from the current configuration, or null.</summary>
    internal static string? StaleReason(SubmitPrayerTimesRequest r, PrayerConfiguration config, UserPreferences prefs)
    {
        if (r.ConfigurationVersion != config.Version)
        {
            return "Configuration version changed.";
        }

        if (r.Method != config.Method || r.AsrMethod != config.AsrMethod || ToDomain(r.Adjustments) != config.Settings.Adjustments)
        {
            return "Calculation settings differ.";
        }

        if (config.HighLatitudeRule != HighLatitudeRule.Automatic && r.AppliedHighLatitudeRule != config.HighLatitudeRule)
        {
            return "High-latitude rule differs.";
        }

        if (decimal.Round(r.Latitude, 4) != decimal.Round(prefs.Latitude, 4)
            || decimal.Round(r.Longitude, 4) != decimal.Round(prefs.Longitude, 4)
            || !string.Equals(r.TimeZoneId, prefs.TimeZoneId, StringComparison.Ordinal))
        {
            return "Location or time zone changed.";
        }

        return null;
    }

    private static PrayerAdjustments ToDomain(PrayerAdjustmentsDto a) => new(a.Fajr, a.Sunrise, a.Dhuhr, a.Asr, a.Maghrib, a.Isha);

    private static PrayerAdjustmentsDto ToDto(PrayerAdjustments a) => new(a.Fajr, a.Sunrise, a.Dhuhr, a.Asr, a.Maghrib, a.Isha);

    private static PrayerConfigurationDto ToDto(PrayerConfiguration c, UserPreferences p) => new(
        c.Method,
        c.AsrMethod,
        c.HighLatitudeRule,
        ToDto(c.Settings.Adjustments),
        c.Version,
        new PrayerLocationDto(p.LocationName, p.Latitude, p.Longitude, p.TimeZoneId),
        c.UpdatedAtUtc);

    private static PrayerTimesDto ToDto(PrayerTimesRecord t) => new(
        t.LocalDate, t.FajrUtc, t.SunriseUtc, t.DhuhrUtc, t.AsrUtc, t.MaghribUtc, t.IshaUtc,
        t.Method, t.AsrMethod, t.HighLatitudeRule,
        new PrayerAdjustmentsDto(t.FajrAdjustment, t.SunriseAdjustment, t.DhuhrAdjustment, t.AsrAdjustment, t.MaghribAdjustment, t.IshaAdjustment),
        t.Latitude, t.Longitude, t.TimeZoneId, t.ConfigurationVersion, t.Engine, t.GeneratedAtUtc);

    private static PrayerLogDto ToDto(PrayerLog l) => new(l.Id, l.LocalDate, l.Prayer, l.Status, l.Source, l.UpdatedAtUtc);
}
