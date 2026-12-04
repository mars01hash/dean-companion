using DeenCompanion.Domain.Users;
using FluentValidation;

namespace DeenCompanion.Modules.UserProfile;

internal sealed class UpdateProfileRequestValidator : AbstractValidator<UpdateProfileRequest>
{
    public UpdateProfileRequestValidator()
    {
        RuleFor(r => r.DisplayName).MaximumLength(Domain.Users.UserProfile.DisplayNameMaxLength);
        RuleFor(r => r.LearningLevel).IsInEnum().When(r => r.LearningLevel.HasValue);
    }
}

internal sealed class LocationDtoValidator : AbstractValidator<LocationDto>
{
    public LocationDtoValidator()
    {
        RuleFor(l => l.Name).NotEmpty().MaximumLength(UserPreferences.LocationNameMaxLength);
        RuleFor(l => l.Latitude).InclusiveBetween(-90m, 90m);
        RuleFor(l => l.Longitude).InclusiveBetween(-180m, 180m);
        RuleFor(l => l.Source).IsInEnum();
    }
}

/// <summary>Rules shared by the preferences update and onboarding requests.</summary>
internal static class PreferenceRules
{
    public static void Language<T>(IRuleBuilder<T, string> rule) =>
        rule.Must(SupportedLanguages.IsSupported).WithMessage("Language must be one of: bn, ar, en.");

    public static void TimeZone<T>(IRuleBuilder<T, string> rule) =>
        rule.NotEmpty()
            .MaximumLength(64)
            .Must(TimeZones.IsValidIana)
            .WithMessage("TimeZoneId must be a valid IANA time zone id, e.g. Asia/Dhaka.");

    public static void DailyTaskLimit<T>(IRuleBuilder<T, int> rule) =>
        rule.InclusiveBetween(UserPreferences.MinDailyTaskLimit, UserPreferences.MaxDailyTaskLimit);

    public static void TaskDuration<T>(IRuleBuilder<T, int> rule) =>
        rule.InclusiveBetween(UserPreferences.MinTaskDurationMinutes, UserPreferences.MaxTaskDurationMinutes);
}

internal sealed class UpdatePreferencesRequestValidator : AbstractValidator<UpdatePreferencesRequest>
{
    public UpdatePreferencesRequestValidator()
    {
        PreferenceRules.Language(RuleFor(r => r.Language));
        RuleFor(r => r.ThemeMode).IsInEnum();
        PreferenceRules.TimeZone(RuleFor(r => r.TimeZoneId));
        RuleFor(r => r.Location).NotNull().SetValidator(new LocationDtoValidator());
        PreferenceRules.DailyTaskLimit(RuleFor(r => r.DailyTaskLimit));
        PreferenceRules.TaskDuration(RuleFor(r => r.PreferredTaskDurationMinutes));
        RuleFor(r => r)
            .Must(r => r.QuietHoursStart.HasValue == r.QuietHoursEnd.HasValue)
            .WithName("QuietHours")
            .WithMessage("Quiet hours need both a start and an end, or neither.");
    }
}

internal sealed class CompleteOnboardingRequestValidator : AbstractValidator<CompleteOnboardingRequest>
{
    public CompleteOnboardingRequestValidator()
    {
        RuleFor(r => r.DisplayName).MaximumLength(Domain.Users.UserProfile.DisplayNameMaxLength);
        RuleFor(r => r.LearningLevel).IsInEnum().When(r => r.LearningLevel.HasValue);
        PreferenceRules.Language(RuleFor(r => r.Language));
        PreferenceRules.TimeZone(RuleFor(r => r.TimeZoneId));
        RuleFor(r => r.Location).NotNull().SetValidator(new LocationDtoValidator());
        PreferenceRules.DailyTaskLimit(RuleFor(r => r.DailyTaskLimit));
        PreferenceRules.TaskDuration(RuleFor(r => r.PreferredTaskDurationMinutes));
    }
}

internal static class TimeZones
{
    /// <summary>
    /// Accepts IANA ids only (e.g. "Asia/Dhaka"), not Windows ids, so stored values
    /// are portable across server and mobile platforms.
    /// </summary>
    public static bool IsValidIana(string? id)
    {
        if (string.IsNullOrWhiteSpace(id) || !id.Contains('/', StringComparison.Ordinal) && id != "UTC")
        {
            return false;
        }

        try
        {
            _ = TimeZoneInfo.FindSystemTimeZoneById(id);
            return true;
        }
        catch (TimeZoneNotFoundException)
        {
            return false;
        }
        catch (InvalidTimeZoneException)
        {
            return false;
        }
    }
}
