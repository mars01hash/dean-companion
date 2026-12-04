namespace DeenCompanion.Domain.Prayer;

/// <summary>
/// Prayer times generated for one user and local date, stored together with
/// every input that produced them (method, Asr method, high-latitude rule,
/// adjustments, coordinates, time zone, configuration version, engine) and the
/// generation time, so each value is traceable (plan Phase 4). Times are
/// computed on the device with the adhan library (D-042) and validated here.
/// One row per user and date; recomputation replaces it.
/// </summary>
public sealed class PrayerTimesRecord
{
    public const int EngineMaxLength = 40;

    private PrayerTimesRecord()
    {
    }

    public PrayerTimesRecord(Guid userId, DateOnly localDate, PrayerTimesData data, DateTimeOffset nowUtc)
    {
        Id = Guid.NewGuid();
        UserId = userId;
        LocalDate = localDate;
        Replace(data, nowUtc);
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public DateOnly LocalDate { get; private set; }

    public DateTimeOffset FajrUtc { get; private set; }

    public DateTimeOffset SunriseUtc { get; private set; }

    public DateTimeOffset DhuhrUtc { get; private set; }

    public DateTimeOffset AsrUtc { get; private set; }

    public DateTimeOffset MaghribUtc { get; private set; }

    public DateTimeOffset IshaUtc { get; private set; }

    public CalculationMethod Method { get; private set; }

    public AsrMethod AsrMethod { get; private set; }

    /// <summary>The rule actually applied (the engine's choice when the setting is Automatic).</summary>
    public HighLatitudeRule HighLatitudeRule { get; private set; }

    public int FajrAdjustment { get; private set; }

    public int SunriseAdjustment { get; private set; }

    public int DhuhrAdjustment { get; private set; }

    public int AsrAdjustment { get; private set; }

    public int MaghribAdjustment { get; private set; }

    public int IshaAdjustment { get; private set; }

    public decimal Latitude { get; private set; }

    public decimal Longitude { get; private set; }

    public string TimeZoneId { get; private set; } = string.Empty;

    public int ConfigurationVersion { get; private set; }

    /// <summary>Calculation engine and version, e.g. "adhan-js 4.4.6".</summary>
    public string Engine { get; private set; } = string.Empty;

    public DateTimeOffset GeneratedAtUtc { get; private set; }

    public DateTimeOffset UpdatedAtUtc { get; private set; }

    public void Replace(PrayerTimesData data, DateTimeOffset nowUtc)
    {
        ArgumentNullException.ThrowIfNull(data);
        FajrUtc = data.FajrUtc;
        SunriseUtc = data.SunriseUtc;
        DhuhrUtc = data.DhuhrUtc;
        AsrUtc = data.AsrUtc;
        MaghribUtc = data.MaghribUtc;
        IshaUtc = data.IshaUtc;
        Method = data.Settings.Method;
        AsrMethod = data.Settings.AsrMethod;
        HighLatitudeRule = data.Settings.HighLatitudeRule;
        FajrAdjustment = data.Settings.Adjustments.Fajr;
        SunriseAdjustment = data.Settings.Adjustments.Sunrise;
        DhuhrAdjustment = data.Settings.Adjustments.Dhuhr;
        AsrAdjustment = data.Settings.Adjustments.Asr;
        MaghribAdjustment = data.Settings.Adjustments.Maghrib;
        IshaAdjustment = data.Settings.Adjustments.Isha;
        Latitude = data.Latitude;
        Longitude = data.Longitude;
        TimeZoneId = data.TimeZoneId;
        ConfigurationVersion = data.ConfigurationVersion;
        Engine = data.Engine;
        GeneratedAtUtc = data.GeneratedAtUtc;
        UpdatedAtUtc = nowUtc;
    }
}

/// <summary>Validated input for <see cref="PrayerTimesRecord"/>.</summary>
public sealed record PrayerTimesData(
    DateTimeOffset FajrUtc,
    DateTimeOffset SunriseUtc,
    DateTimeOffset DhuhrUtc,
    DateTimeOffset AsrUtc,
    DateTimeOffset MaghribUtc,
    DateTimeOffset IshaUtc,
    PrayerSettings Settings,
    decimal Latitude,
    decimal Longitude,
    string TimeZoneId,
    int ConfigurationVersion,
    string Engine,
    DateTimeOffset GeneratedAtUtc);
