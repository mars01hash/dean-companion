using DeenCompanion.Domain.Users;
using FluentValidation;

namespace DeenCompanion.Modules.Identity;

internal static class AuthRules
{
    public const int EmailMaxLength = 256;
    public const int PasswordMinLength = 10; // also enforced by ASP.NET Core Identity options
    public const int PasswordMaxLength = 128;
}

internal sealed class DeviceInfoValidator : AbstractValidator<DeviceInfo>
{
    public DeviceInfoValidator()
    {
        RuleFor(d => d.InstallId).NotEmpty().MaximumLength(UserDevice.InstallIdMaxLength);
        RuleFor(d => d.Platform).IsInEnum();
        RuleFor(d => d.Name).MaximumLength(UserDevice.NameMaxLength);
    }
}

internal sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(r => r.Email).NotEmpty().EmailAddress().MaximumLength(AuthRules.EmailMaxLength);
        RuleFor(r => r.Password).NotEmpty().MinimumLength(AuthRules.PasswordMinLength).MaximumLength(AuthRules.PasswordMaxLength);
        RuleFor(r => r.DisplayName).MaximumLength(UserProfile.DisplayNameMaxLength);
        RuleFor(r => r.Language)
            .Must(SupportedLanguages.IsSupported)
            .When(r => r.Language is not null)
            .WithMessage("Language must be one of: bn, ar, en.");
        RuleFor(r => r.Device!).SetValidator(new DeviceInfoValidator()).When(r => r.Device is not null);
    }
}

internal sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(r => r.Email).NotEmpty().MaximumLength(AuthRules.EmailMaxLength);
        RuleFor(r => r.Password).NotEmpty().MaximumLength(AuthRules.PasswordMaxLength);
        RuleFor(r => r.Device!).SetValidator(new DeviceInfoValidator()).When(r => r.Device is not null);
    }
}

internal sealed class RefreshRequestValidator : AbstractValidator<RefreshRequest>
{
    public RefreshRequestValidator()
    {
        RuleFor(r => r.RefreshToken).NotEmpty().MaximumLength(200);
    }
}
