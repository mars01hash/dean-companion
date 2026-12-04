using DeenCompanion.Modules.Quran.Import;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace DeenCompanion.Modules.Quran;

public static class QuranModule
{
    /// <summary>Folder (next to the binaries) holding approved content files and manifests.</summary>
    public static string ContentRoot => Path.Combine(AppContext.BaseDirectory, "Content");

    public static IServiceCollection AddQuranModule(this IServiceCollection services)
    {
        services.AddScoped<QuranContentImporter>();
        services.AddValidatorsFromAssemblyContaining<CreateBookmarkRequestValidator>(includeInternalTypes: true);
        return services;
    }
}
