using DeenCompanion.Domain.Content;
using DeenCompanion.Domain.Identity;
using DeenCompanion.Domain.Prayer;
using DeenCompanion.Domain.Quran;
using DeenCompanion.Domain.Tasks;
using DeenCompanion.Domain.Users;
using DeenCompanion.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DeenCompanion.Infrastructure.Persistence;

/// <summary>
/// Single EF Core context for the modular monolith (D-008). Each module's tables
/// live in their own SQL schema; configurations are in Persistence/Configurations.
/// </summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options)
{
    public const string IdentitySchema = "identity";
    public const string ProfileSchema = "profile";
    public const string PrayerSchema = "prayer";
    public const string TasksSchema = "tasks";
    public const string ContentSchema = "content";
    public const string QuranSchema = "quran";

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<UserDevice> UserDevices => Set<UserDevice>();

    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();

    public DbSet<UserPreferences> UserPreferences => Set<UserPreferences>();

    public DbSet<PrayerConfiguration> PrayerConfigurations => Set<PrayerConfiguration>();

    public DbSet<PrayerTimesRecord> PrayerTimes => Set<PrayerTimesRecord>();

    public DbSet<PrayerLog> PrayerLogs => Set<PrayerLog>();

    public DbSet<TaskTemplate> TaskTemplates => Set<TaskTemplate>();

    public DbSet<DailyTask> DailyTasks => Set<DailyTask>();

    public DbSet<ContentVersion> ContentVersions => Set<ContentVersion>();

    public DbSet<QuranSurah> QuranSurahs => Set<QuranSurah>();

    public DbSet<QuranAyah> QuranAyahs => Set<QuranAyah>();

    public DbSet<QuranTranslationText> QuranTranslations => Set<QuranTranslationText>();

    public DbSet<QuranBookmark> QuranBookmarks => Set<QuranBookmark>();

    public DbSet<QuranReadingSession> QuranReadingSessions => Set<QuranReadingSession>();

    public DbSet<QuranQuizQuestion> QuranQuizQuestions => Set<QuranQuizQuestion>();

    public DbSet<QuranQuizAttempt> QuranQuizAttempts => Set<QuranQuizAttempt>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>().ToTable("Users", IdentitySchema);
        builder.Entity<IdentityRole<Guid>>().ToTable("Roles", IdentitySchema);
        builder.Entity<IdentityUserRole<Guid>>().ToTable("UserRoles", IdentitySchema);
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("UserClaims", IdentitySchema);
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("UserLogins", IdentitySchema);
        builder.Entity<IdentityUserToken<Guid>>().ToTable("UserTokens", IdentitySchema);
        builder.Entity<IdentityRoleClaim<Guid>>().ToTable("RoleClaims", IdentitySchema);

        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        ArgumentNullException.ThrowIfNull(configurationBuilder);
        // Enums are stored as readable strings rather than integers.
        configurationBuilder.Properties<Enum>().HaveConversion<string>().HaveMaxLength(32);
    }
}
