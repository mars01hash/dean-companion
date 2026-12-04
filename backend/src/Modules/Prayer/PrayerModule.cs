using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace DeenCompanion.Modules.Prayer;

public static class PrayerModule
{
    public static IServiceCollection AddPrayerModule(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<CreatePrayerLogRequestValidator>(includeInternalTypes: true);
        return services;
    }
}
