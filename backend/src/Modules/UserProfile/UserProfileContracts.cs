using DeenCompanion.Domain.Users;

namespace DeenCompanion.Modules.UserProfile;

/// <param name="Name">Place name shown to the user, e.g. "Dhaka, Bangladesh".</param>
/// <param name="Latitude">Degrees, -90..90 (WGS-84).</param>
/// <param name="Longitude">Degrees, -180..180 (WGS-84).</param>
/// <param name="Source">Default, Preset, Device or Manual.</param>
public sealed record LocationDto(string Name, decimal Latitude, decimal Longitude, LocationSource Source);

public sealed record ProfileDto(
    string? DisplayName,
    LearningLevel? LearningLevel,
    DateTimeOffset? OnboardingCompletedAtUtc,
    DateTimeOffset UpdatedAtUtc);

/// <param name="Language">bn, ar or en.</param>
/// <param name="ThemeMode">System, Light or Dark.</param>
/// <param name="TimeZoneId">IANA time zone id, e.g. Asia/Dhaka.</param>
/// <param name="Location">Home location (default Dhaka, Bangladesh).</param>
/// <param name="DailyTaskLimit">Maximum daily tasks (1–10).</param>
/// <param name="PreferredTaskDurationMinutes">Preferred task length in minutes (1–60).</param>
/// <param name="NotificationsEnabled">User opted in to reminders.</param>
/// <param name="QuietHoursStart">Local time (HH:mm:ss) when quiet hours start, or null.</param>
/// <param name="QuietHoursEnd">Local time when quiet hours end, or null.</param>
/// <param name="UpdatedAtUtc">Last change.</param>
public sealed record PreferencesDto(
    string Language,
    ThemeMode ThemeMode,
    string TimeZoneId,
    LocationDto Location,
    int DailyTaskLimit,
    int PreferredTaskDurationMinutes,
    bool NotificationsEnabled,
    TimeOnly? QuietHoursStart,
    TimeOnly? QuietHoursEnd,
    DateTimeOffset UpdatedAtUtc);

/// <summary>The signed-in user's account, profile and preferences.</summary>
public sealed record MeResponse(Guid UserId, string Email, ProfileDto Profile, PreferencesDto Preferences);

public sealed record UpdateProfileRequest(string? DisplayName, LearningLevel? LearningLevel);

/// <summary>Replaces all preferences. Send every field.</summary>
public sealed record UpdatePreferencesRequest(
    string Language,
    ThemeMode ThemeMode,
    string TimeZoneId,
    LocationDto Location,
    int DailyTaskLimit,
    int PreferredTaskDurationMinutes,
    bool NotificationsEnabled,
    TimeOnly? QuietHoursStart,
    TimeOnly? QuietHoursEnd);

/// <summary>
/// Everything collected by onboarding, saved atomically. Marks onboarding complete.
/// Theme and quiet hours keep their current values.
/// </summary>
public sealed record CompleteOnboardingRequest(
    string? DisplayName,
    LearningLevel? LearningLevel,
    string Language,
    string TimeZoneId,
    LocationDto Location,
    int DailyTaskLimit,
    int PreferredTaskDurationMinutes,
    bool NotificationsEnabled);
