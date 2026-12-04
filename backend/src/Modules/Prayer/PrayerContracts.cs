using DeenCompanion.Domain.Prayer;

namespace DeenCompanion.Modules.Prayer;

/// <summary>Manual adjustments in minutes (−30..30) per time.</summary>
public sealed record PrayerAdjustmentsDto(int Fajr, int Sunrise, int Dhuhr, int Asr, int Maghrib, int Isha);

/// <summary>Location and time zone used for calculation (from the user's preferences).</summary>
public sealed record PrayerLocationDto(string Name, decimal Latitude, decimal Longitude, string TimeZoneId);

/// <param name="Method">Calculation method (no default; chosen by the user).</param>
/// <param name="AsrMethod">Standard (shadow ×1) or Hanafi (shadow ×2).</param>
/// <param name="HighLatitudeRule">Automatic (engine's recommendation) or an explicit rule.</param>
/// <param name="Adjustments">Manual minute adjustments.</param>
/// <param name="Version">Increments when any calculation setting changes.</param>
/// <param name="Location">Where and in which time zone times are calculated.</param>
/// <param name="UpdatedAtUtc">Last change.</param>
public sealed record PrayerConfigurationDto(
    CalculationMethod Method,
    AsrMethod AsrMethod,
    HighLatitudeRule HighLatitudeRule,
    PrayerAdjustmentsDto Adjustments,
    int Version,
    PrayerLocationDto Location,
    DateTimeOffset UpdatedAtUtc);

public sealed record UpdatePrayerConfigurationRequest(
    CalculationMethod Method,
    AsrMethod AsrMethod,
    HighLatitudeRule HighLatitudeRule,
    PrayerAdjustmentsDto Adjustments);

/// <summary>
/// Times computed on the device for one local date, with the inputs used.
/// The server checks that the inputs match the user's current configuration.
/// </summary>
public sealed record SubmitPrayerTimesRequest(
    DateTimeOffset FajrUtc,
    DateTimeOffset SunriseUtc,
    DateTimeOffset DhuhrUtc,
    DateTimeOffset AsrUtc,
    DateTimeOffset MaghribUtc,
    DateTimeOffset IshaUtc,
    int ConfigurationVersion,
    CalculationMethod Method,
    AsrMethod AsrMethod,
    HighLatitudeRule AppliedHighLatitudeRule,
    PrayerAdjustmentsDto Adjustments,
    decimal Latitude,
    decimal Longitude,
    string TimeZoneId,
    string Engine,
    DateTimeOffset GeneratedAtUtc);

public sealed record PrayerTimesDto(
    DateOnly LocalDate,
    DateTimeOffset FajrUtc,
    DateTimeOffset SunriseUtc,
    DateTimeOffset DhuhrUtc,
    DateTimeOffset AsrUtc,
    DateTimeOffset MaghribUtc,
    DateTimeOffset IshaUtc,
    CalculationMethod Method,
    AsrMethod AsrMethod,
    HighLatitudeRule HighLatitudeRule,
    PrayerAdjustmentsDto Adjustments,
    decimal Latitude,
    decimal Longitude,
    string TimeZoneId,
    int ConfigurationVersion,
    string Engine,
    DateTimeOffset GeneratedAtUtc);

/// <param name="Source">Always SelfReported: the app cannot observe prayer.</param>
public sealed record PrayerLogDto(Guid Id, DateOnly LocalDate, DailyPrayer Prayer, PrayerStatus Status, PrayerLogSource Source, DateTimeOffset UpdatedAtUtc);

public sealed record CreatePrayerLogRequest(DateOnly LocalDate, DailyPrayer Prayer, PrayerStatus Status);

public sealed record UpdatePrayerLogRequest(PrayerStatus Status);

public sealed record PrayerDaySummaryDto(DateOnly LocalDate, IReadOnlyDictionary<DailyPrayer, PrayerStatus> Statuses);

/// <summary>Factual monthly overview of self-reported logs. Not a score.</summary>
public sealed record MonthlySummaryDto(
    int Year,
    int Month,
    IReadOnlyList<PrayerDaySummaryDto> Days,
    IReadOnlyDictionary<PrayerStatus, int> Totals,
    PrayerLogSource Source);
