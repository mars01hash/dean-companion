namespace DeenCompanion.Domain.Prayer;

/// <summary>
/// The user's chosen prayer-time calculation settings. A row exists only after
/// the user has chosen a method — there is no default (D-043). Location and
/// time zone come from the user's preferences.
/// </summary>
public sealed class PrayerConfiguration
{
    public const int MaxAdjustmentMinutes = 30;

    private PrayerConfiguration()
    {
    }

    public PrayerConfiguration(Guid userId, PrayerSettings settings, DateTimeOffset nowUtc)
    {
        UserId = userId;
        Apply(settings);
        Version = 1;
        CreatedAtUtc = nowUtc;
        UpdatedAtUtc = nowUtc;
    }

    public Guid UserId { get; private set; }

    public CalculationMethod Method { get; private set; }

    public AsrMethod AsrMethod { get; private set; }

    public HighLatitudeRule HighLatitudeRule { get; private set; }

    public int FajrAdjustment { get; private set; }

    public int SunriseAdjustment { get; private set; }

    public int DhuhrAdjustment { get; private set; }

    public int AsrAdjustment { get; private set; }

    public int MaghribAdjustment { get; private set; }

    public int IshaAdjustment { get; private set; }

    /// <summary>Increments whenever a calculation setting changes; stored with generated times.</summary>
    public int Version { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset UpdatedAtUtc { get; private set; }

    public byte[] RowVersion { get; private set; } = [];

    public PrayerSettings Settings => new(
        Method,
        AsrMethod,
        HighLatitudeRule,
        new PrayerAdjustments(FajrAdjustment, SunriseAdjustment, DhuhrAdjustment, AsrAdjustment, MaghribAdjustment, IshaAdjustment));

    /// <summary>Applies new settings; bumps <see cref="Version"/> only if something changed.</summary>
    public bool Update(PrayerSettings settings, DateTimeOffset nowUtc)
    {
        ArgumentNullException.ThrowIfNull(settings);
        if (settings == Settings)
        {
            return false;
        }

        Apply(settings);
        Version++;
        UpdatedAtUtc = nowUtc;
        return true;
    }

    private void Apply(PrayerSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        if (!Enum.IsDefined(settings.Method) || !Enum.IsDefined(settings.AsrMethod) || !Enum.IsDefined(settings.HighLatitudeRule))
        {
            throw new ArgumentOutOfRangeException(nameof(settings), "Unknown calculation setting.");
        }

        settings.Adjustments.Validate();
        Method = settings.Method;
        AsrMethod = settings.AsrMethod;
        HighLatitudeRule = settings.HighLatitudeRule;
        FajrAdjustment = settings.Adjustments.Fajr;
        SunriseAdjustment = settings.Adjustments.Sunrise;
        DhuhrAdjustment = settings.Adjustments.Dhuhr;
        AsrAdjustment = settings.Adjustments.Asr;
        MaghribAdjustment = settings.Adjustments.Maghrib;
        IshaAdjustment = settings.Adjustments.Isha;
    }
}

/// <summary>Manual per-time adjustments in minutes (−30..30).</summary>
public sealed record PrayerAdjustments(int Fajr, int Sunrise, int Dhuhr, int Asr, int Maghrib, int Isha)
{
    public static PrayerAdjustments None { get; } = new(0, 0, 0, 0, 0, 0);

    public IEnumerable<int> All => [Fajr, Sunrise, Dhuhr, Asr, Maghrib, Isha];

    public void Validate()
    {
        if (All.Any(m => Math.Abs(m) > PrayerConfiguration.MaxAdjustmentMinutes))
        {
            throw new ArgumentOutOfRangeException(nameof(PrayerAdjustments), "Adjustments must be between -30 and 30 minutes.");
        }
    }
}

public sealed record PrayerSettings(
    CalculationMethod Method,
    AsrMethod AsrMethod,
    HighLatitudeRule HighLatitudeRule,
    PrayerAdjustments Adjustments);
