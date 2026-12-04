namespace DeenCompanion.Domain.Users;

/// <summary>App preferences, one row per user.</summary>
public sealed class UserPreferences
{
    public const string DefaultTimeZoneId = "Asia/Dhaka";
    public const int DefaultDailyTaskLimit = 3;
    public const int MinDailyTaskLimit = 1;
    public const int MaxDailyTaskLimit = 10;
    public const int DefaultTaskDurationMinutes = 5;
    public const int MinTaskDurationMinutes = 1;
    public const int MaxTaskDurationMinutes = 60;
    public const int LocationNameMaxLength = 100;

    /// <summary>Initial location: Dhaka, Bangladesh (approximate city centre, D-036).</summary>
    public const string DefaultLocationName = "Dhaka, Bangladesh";
    public const decimal DefaultLatitude = 23.8103m;
    public const decimal DefaultLongitude = 90.4125m;

    private UserPreferences()
    {
    }

    public UserPreferences(Guid userId, string language, DateTimeOffset nowUtc)
    {
        UserId = userId;
        Language = SupportedLanguages.IsSupported(language) ? language : SupportedLanguages.English;
        ThemeMode = ThemeMode.System;
        TimeZoneId = DefaultTimeZoneId;
        DailyTaskLimit = DefaultDailyTaskLimit;
        PreferredTaskDurationMinutes = DefaultTaskDurationMinutes;
        NotificationsEnabled = false; // opt-in only, after the permission explanation
        LocationName = DefaultLocationName;
        Latitude = DefaultLatitude;
        Longitude = DefaultLongitude;
        LocationSource = LocationSource.Default;
        UpdatedAtUtc = nowUtc;
    }

    public Guid UserId { get; private set; }

    /// <summary>One of <see cref="SupportedLanguages"/>.</summary>
    public string Language { get; private set; } = SupportedLanguages.English;

    public ThemeMode ThemeMode { get; private set; }

    /// <summary>IANA time zone id, e.g. "Asia/Dhaka".</summary>
    public string TimeZoneId { get; private set; } = DefaultTimeZoneId;

    public int DailyTaskLimit { get; private set; }

    public int PreferredTaskDurationMinutes { get; private set; }

    public bool NotificationsEnabled { get; private set; }

    /// <summary>Local start of quiet hours (no reminders). Null when quiet hours are off.</summary>
    public TimeOnly? QuietHoursStart { get; private set; }

    public TimeOnly? QuietHoursEnd { get; private set; }

    /// <summary>User-visible place name, e.g. "Dhaka, Bangladesh".</summary>
    public string LocationName { get; private set; } = DefaultLocationName;

    /// <summary>WGS-84 latitude in degrees (-90..90). Used for prayer times from Phase 4.</summary>
    public decimal Latitude { get; private set; }

    /// <summary>WGS-84 longitude in degrees (-180..180).</summary>
    public decimal Longitude { get; private set; }

    public LocationSource LocationSource { get; private set; }

    public DateTimeOffset UpdatedAtUtc { get; private set; }

    public byte[] RowVersion { get; private set; } = [];

    public void Update(
        string language,
        ThemeMode themeMode,
        string timeZoneId,
        int dailyTaskLimit,
        int preferredTaskDurationMinutes,
        bool notificationsEnabled,
        TimeOnly? quietHoursStart,
        TimeOnly? quietHoursEnd,
        DateTimeOffset nowUtc)
    {
        if (!SupportedLanguages.IsSupported(language))
        {
            throw new ArgumentOutOfRangeException(nameof(language), language, "Unsupported language.");
        }

        if (dailyTaskLimit is < MinDailyTaskLimit or > MaxDailyTaskLimit)
        {
            throw new ArgumentOutOfRangeException(nameof(dailyTaskLimit));
        }

        if (preferredTaskDurationMinutes is < MinTaskDurationMinutes or > MaxTaskDurationMinutes)
        {
            throw new ArgumentOutOfRangeException(nameof(preferredTaskDurationMinutes));
        }

        if (quietHoursStart.HasValue != quietHoursEnd.HasValue)
        {
            throw new ArgumentException("Quiet hours need both a start and an end, or neither.");
        }

        Language = language;
        ThemeMode = themeMode;
        TimeZoneId = timeZoneId;
        DailyTaskLimit = dailyTaskLimit;
        PreferredTaskDurationMinutes = preferredTaskDurationMinutes;
        NotificationsEnabled = notificationsEnabled;
        QuietHoursStart = quietHoursStart;
        QuietHoursEnd = quietHoursEnd;
        UpdatedAtUtc = nowUtc;
    }

    public void SetLocation(string name, decimal latitude, decimal longitude, LocationSource source, DateTimeOffset nowUtc)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > LocationNameMaxLength)
        {
            throw new ArgumentException("Location name is required (max 100 characters).", nameof(name));
        }

        if (latitude is < -90m or > 90m)
        {
            throw new ArgumentOutOfRangeException(nameof(latitude));
        }

        if (longitude is < -180m or > 180m)
        {
            throw new ArgumentOutOfRangeException(nameof(longitude));
        }

        LocationName = name.Trim();
        Latitude = decimal.Round(latitude, 6);
        Longitude = decimal.Round(longitude, 6);
        LocationSource = source;
        UpdatedAtUtc = nowUtc;
    }
}
