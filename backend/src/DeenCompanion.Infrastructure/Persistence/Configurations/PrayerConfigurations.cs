using DeenCompanion.Domain.Prayer;
using DeenCompanion.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DeenCompanion.Infrastructure.Persistence.Configurations;

internal sealed class PrayerConfigurationConfiguration : IEntityTypeConfiguration<PrayerConfiguration>
{
    private static readonly string[] AdjustedTimes = ["Fajr", "Sunrise", "Dhuhr", "Asr", "Maghrib", "Isha"];

    public void Configure(EntityTypeBuilder<PrayerConfiguration> builder)
    {
        builder.ToTable("PrayerConfigurations", AppDbContext.PrayerSchema, t =>
        {
            foreach (var column in AdjustedTimes)
            {
                t.HasCheckConstraint($"CK_PrayerConfigurations_{column}Adjustment", $"[{column}Adjustment] BETWEEN -30 AND 30");
            }

            t.HasCheckConstraint("CK_PrayerConfigurations_Version", "[Version] >= 1");
        });
        builder.HasKey(c => c.UserId);
        builder.Property(c => c.UserId).ValueGeneratedNever();
        builder.Property(c => c.RowVersion).IsRowVersion();
        builder.Ignore(c => c.Settings);
        builder.HasOne<ApplicationUser>().WithOne().HasForeignKey<PrayerConfiguration>(c => c.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class PrayerTimesRecordConfiguration : IEntityTypeConfiguration<PrayerTimesRecord>
{
    public void Configure(EntityTypeBuilder<PrayerTimesRecord> builder)
    {
        builder.ToTable("PrayerTimes", AppDbContext.PrayerSchema, t =>
            t.HasCheckConstraint(
                "CK_PrayerTimes_Order",
                "[FajrUtc] < [SunriseUtc] AND [SunriseUtc] < [DhuhrUtc] AND [DhuhrUtc] < [AsrUtc] AND [AsrUtc] < [MaghribUtc] AND [MaghribUtc] < [IshaUtc]"));
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();
        builder.Property(p => p.Latitude).HasPrecision(9, 6);
        builder.Property(p => p.Longitude).HasPrecision(9, 6);
        builder.Property(p => p.TimeZoneId).HasMaxLength(64).IsUnicode(false);
        builder.Property(p => p.Engine).HasMaxLength(PrayerTimesRecord.EngineMaxLength).IsUnicode(false);
        builder.HasIndex(p => new { p.UserId, p.LocalDate }).IsUnique();
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(p => p.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class PrayerLogConfiguration : IEntityTypeConfiguration<PrayerLog>
{
    public void Configure(EntityTypeBuilder<PrayerLog> builder)
    {
        builder.ToTable("PrayerLogs", AppDbContext.PrayerSchema);
        builder.HasKey(l => l.Id);
        builder.Property(l => l.Id).ValueGeneratedNever();
        builder.Property(l => l.RowVersion).IsRowVersion();
        // One record per user, local day and prayer: duplicates are impossible.
        builder.HasIndex(l => new { l.UserId, l.LocalDate, l.Prayer }).IsUnique();
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(l => l.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
