using DeenCompanion.Application.Users;
using DeenCompanion.Infrastructure.Identity;
using DeenCompanion.Infrastructure.Persistence;
using DeenCompanion.Modules.Quran;
using DeenCompanion.Modules.Quran.Import;
using DeenCompanion.Modules.Quran.Quiz;
using DeenCompanion.Modules.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DeenCompanion.API.Startup;

/// <summary>Options for database start-up behaviour (section "Database").</summary>
public sealed class DatabaseStartupOptions
{
    public const string SectionName = "Database";

    /// <summary>Apply pending EF Core migrations at start-up. Enable for development only.</summary>
    public bool ApplyMigrationsOnStartup { get; set; }

    /// <summary>Upsert reviewed content (task templates) from database/seed at start-up.</summary>
    public bool SeedContent { get; set; } = true;
}

/// <summary>
/// Development seed user (section "DevSeed"). No credentials are stored in source:
/// set DevSeed:Email and DevSeed:Password with user-secrets to enable it.
/// </summary>
public sealed class DevSeedOptions
{
    public const string SectionName = "DevSeed";

    public string? Email { get; set; }

    public string? Password { get; set; }

    public string? DisplayName { get; set; }
}

public static partial class DatabaseInitializer
{
    public static async Task InitializeAsync(WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var options = app.Configuration.GetSection(DatabaseStartupOptions.SectionName).Get<DatabaseStartupOptions>() ?? new();
        await using var scope = app.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DatabaseInitializer));

        if (options.ApplyMigrationsOnStartup)
        {
            var db = services.GetRequiredService<AppDbContext>();
            await db.Database.MigrateAsync();
            LogMigrated(logger);
        }

        if (options.SeedContent)
        {
            var changed = await TaskTemplateSeeder.SeedAsync(
                services.GetRequiredService<AppDbContext>(), services.GetRequiredService<TimeProvider>());
            LogTemplatesSeeded(logger, changed);

            // Approved Quran text and translations (verbatim, checksum-verified, idempotent).
            var results = await services.GetRequiredService<QuranContentImporter>().ImportDirectoryAsync(QuranModule.ContentRoot);
            foreach (var result in results)
            {
                LogContentImport(logger, result.SourceKey, result.Version, result.Outcome, result.Rows);
            }

            // Reviewed quiz question bank (validated as a whole; empty until a reviewer approves questions).
            var added = await QuizBankSeeder.SeedAsync(services.GetRequiredService<AppDbContext>(), services.GetRequiredService<TimeProvider>());
            LogQuizBankSeeded(logger, added);
        }

        if (app.Environment.IsDevelopment())
        {
            await SeedDevelopmentUserAsync(app.Configuration, services, logger);
        }
    }

    private static async Task SeedDevelopmentUserAsync(IConfiguration configuration, IServiceProvider services, ILogger logger)
    {
        var seed = configuration.GetSection(DevSeedOptions.SectionName).Get<DevSeedOptions>();
        if (seed is null || string.IsNullOrWhiteSpace(seed.Email) || string.IsNullOrWhiteSpace(seed.Password))
        {
            return;
        }

        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        if (await users.FindByEmailAsync(seed.Email) is not null)
        {
            return;
        }

        var now = services.GetRequiredService<TimeProvider>().GetUtcNow();
        var user = new ApplicationUser { Id = Guid.NewGuid(), UserName = seed.Email, Email = seed.Email, CreatedAtUtc = now };
        var result = await users.CreateAsync(user, seed.Password);
        if (!result.Succeeded)
        {
            LogSeedFailed(logger, string.Join("; ", result.Errors.Select(e => e.Code)));
            return;
        }

        services.GetRequiredService<IUserProvisioning>().Provision(user.Id, seed.DisplayName, null, now);
        await services.GetRequiredService<AppDbContext>().SaveChangesAsync();
        LogSeeded(logger, user.Id);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Database migrations applied")]
    private static partial void LogMigrated(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Task templates created or updated: {Count}")]
    private static partial void LogTemplatesSeeded(ILogger logger, int count);

    [LoggerMessage(Level = LogLevel.Information, Message = "Content {SourceKey} v{Version}: {Outcome} ({Rows} rows)")]
    private static partial void LogContentImport(ILogger logger, string sourceKey, string version, ImportOutcome outcome, int rows);

    [LoggerMessage(Level = LogLevel.Information, Message = "Reviewed quiz questions added: {Count}")]
    private static partial void LogQuizBankSeeded(ILogger logger, int count);

    [LoggerMessage(Level = LogLevel.Information, Message = "Development seed user {UserId} created")]
    private static partial void LogSeeded(ILogger logger, Guid userId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Development seed user could not be created: {ErrorCodes}")]
    private static partial void LogSeedFailed(ILogger logger, string errorCodes);
}
