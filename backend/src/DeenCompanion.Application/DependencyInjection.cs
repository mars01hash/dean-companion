using Microsoft.Extensions.DependencyInjection;

namespace DeenCompanion.Application;

public static class DependencyInjection
{
    /// <summary>Registers application-layer services. Modules add theirs in later phases.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        return services;
    }
}
