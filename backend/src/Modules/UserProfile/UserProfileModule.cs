using DeenCompanion.Application.Users;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace DeenCompanion.Modules.UserProfile;

public static class UserProfileModule
{
    public static IServiceCollection AddUserProfileModule(this IServiceCollection services)
    {
        services.AddScoped<IUserProvisioning, UserProvisioning>();
        services.AddValidatorsFromAssemblyContaining<UpdatePreferencesRequestValidator>(includeInternalTypes: true);
        return services;
    }
}
