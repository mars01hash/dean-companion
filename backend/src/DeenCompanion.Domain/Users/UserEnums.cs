namespace DeenCompanion.Domain.Users;

/// <summary>UI language codes supported by the app.</summary>
public static class SupportedLanguages
{
    public const string Bangla = "bn";
    public const string Arabic = "ar";
    public const string English = "en";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal) { Bangla, Arabic, English };

    public static bool IsSupported(string? code) => code is not null && All.Contains(code);
}

public enum ThemeMode
{
    System = 0,
    Light = 1,
    Dark = 2,
}

/// <summary>Self-selected learning level. Used to size tasks; never a measure of faith.</summary>
public enum LearningLevel
{
    Beginner = 0,
    Intermediate = 1,
    Advanced = 2,
}

/// <summary>How the user's location was chosen.</summary>
public enum LocationSource
{
    /// <summary>Initial default (Dhaka, Bangladesh).</summary>
    Default = 0,

    /// <summary>Picked from the app's city list.</summary>
    Preset = 1,

    /// <summary>From the device's location service (with the user's permission).</summary>
    Device = 2,

    /// <summary>Entered by the user.</summary>
    Manual = 3,
}

public enum DevicePlatform
{
    Android = 0,
    Ios = 1,
    Web = 2,
}
