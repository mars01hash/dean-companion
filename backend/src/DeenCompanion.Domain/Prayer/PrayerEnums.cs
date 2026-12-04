namespace DeenCompanion.Domain.Prayer;

/// <summary>
/// Recognised calculation methods, named as in the adhan library used on the
/// device (D-042). There is deliberately no default method (D-043).
/// </summary>
public enum CalculationMethod
{
    MuslimWorldLeague = 1,
    Egyptian = 2,
    Karachi = 3,
    UmmAlQura = 4,
    Dubai = 5,
    MoonsightingCommittee = 6,
    NorthAmerica = 7,
    Kuwait = 8,
    Qatar = 9,
    Singapore = 10,
    Tehran = 11,
    Turkey = 12,
}

/// <summary>Juristic method for Asr: shadow length ×1 (Standard) or ×2 (Hanafi).</summary>
public enum AsrMethod
{
    /// <summary>Shafi'i, Maliki, Hanbali (shadow ×1).</summary>
    Standard = 1,

    /// <summary>Hanafi (shadow ×2).</summary>
    Hanafi = 2,
}

/// <summary>High-latitude rule. <see cref="Automatic"/> lets the engine pick its recommended rule.</summary>
public enum HighLatitudeRule
{
    Automatic = 0,
    MiddleOfTheNight = 1,
    SeventhOfTheNight = 2,
    TwilightAngle = 3,
}

/// <summary>The five daily prayers tracked by the app.</summary>
public enum DailyPrayer
{
    Fajr = 1,
    Dhuhr = 2,
    Asr = 3,
    Maghrib = 4,
    Isha = 5,
}

public enum PrayerStatus
{
    NotMarked = 0,
    Completed = 1,
    Missed = 2,
    Excused = 3,
    CompletedLate = 4,
}

/// <summary>How a prayer log was recorded. Only self-reporting exists (plan §2.4).</summary>
public enum PrayerLogSource
{
    SelfReported = 1,
}
