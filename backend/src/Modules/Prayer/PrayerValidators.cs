using DeenCompanion.Domain.Prayer;
using FluentValidation;

namespace DeenCompanion.Modules.Prayer;

internal sealed class PrayerAdjustmentsValidator : AbstractValidator<PrayerAdjustmentsDto>
{
    public PrayerAdjustmentsValidator()
    {
        const int max = PrayerConfiguration.MaxAdjustmentMinutes;
        RuleFor(a => a.Fajr).InclusiveBetween(-max, max);
        RuleFor(a => a.Sunrise).InclusiveBetween(-max, max);
        RuleFor(a => a.Dhuhr).InclusiveBetween(-max, max);
        RuleFor(a => a.Asr).InclusiveBetween(-max, max);
        RuleFor(a => a.Maghrib).InclusiveBetween(-max, max);
        RuleFor(a => a.Isha).InclusiveBetween(-max, max);
    }
}

internal sealed class UpdatePrayerConfigurationRequestValidator : AbstractValidator<UpdatePrayerConfigurationRequest>
{
    public UpdatePrayerConfigurationRequestValidator()
    {
        RuleFor(r => r.Method).IsInEnum();
        RuleFor(r => r.AsrMethod).IsInEnum();
        RuleFor(r => r.HighLatitudeRule).IsInEnum();
        RuleFor(r => r.Adjustments).NotNull().SetValidator(new PrayerAdjustmentsValidator());
    }
}

internal sealed class SubmitPrayerTimesRequestValidator : AbstractValidator<SubmitPrayerTimesRequest>
{
    public SubmitPrayerTimesRequestValidator()
    {
        RuleFor(r => r.Method).IsInEnum();
        RuleFor(r => r.AsrMethod).IsInEnum();
        RuleFor(r => r.AppliedHighLatitudeRule).IsInEnum().NotEqual(HighLatitudeRule.Automatic)
            .WithMessage("AppliedHighLatitudeRule must be the rule the engine actually used.");
        RuleFor(r => r.Adjustments).NotNull().SetValidator(new PrayerAdjustmentsValidator());
        RuleFor(r => r.Latitude).InclusiveBetween(-90m, 90m);
        RuleFor(r => r.Longitude).InclusiveBetween(-180m, 180m);
        RuleFor(r => r.TimeZoneId).NotEmpty().MaximumLength(64);
        RuleFor(r => r.Engine).NotEmpty().MaximumLength(PrayerTimesRecord.EngineMaxLength);
        RuleFor(r => r.ConfigurationVersion).GreaterThanOrEqualTo(1);
        RuleFor(r => r)
            .Must(r => r.FajrUtc < r.SunriseUtc && r.SunriseUtc < r.DhuhrUtc && r.DhuhrUtc < r.AsrUtc
                       && r.AsrUtc < r.MaghribUtc && r.MaghribUtc < r.IshaUtc)
            .WithName("Times")
            .WithMessage("Times must be in order: Fajr < Sunrise < Dhuhr < Asr < Maghrib < Isha.");
    }
}

internal sealed class CreatePrayerLogRequestValidator : AbstractValidator<CreatePrayerLogRequest>
{
    public CreatePrayerLogRequestValidator()
    {
        RuleFor(r => r.Prayer).IsInEnum();
        RuleFor(r => r.Status).IsInEnum();
    }
}

internal sealed class UpdatePrayerLogRequestValidator : AbstractValidator<UpdatePrayerLogRequest>
{
    public UpdatePrayerLogRequestValidator()
    {
        RuleFor(r => r.Status).IsInEnum();
    }
}
