using DeenCompanion.Domain.Identity;
using DeenCompanion.Domain.Users;
using DeenCompanion.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DeenCompanion.Infrastructure.Persistence.Configurations;

internal sealed class UserProfileConfiguration : IEntityTypeConfiguration<UserProfile>
{
    public void Configure(EntityTypeBuilder<UserProfile> builder)
    {
        builder.ToTable("UserProfiles", AppDbContext.ProfileSchema);
        builder.HasKey(p => p.UserId);
        builder.Property(p => p.UserId).ValueGeneratedNever();
        builder.Property(p => p.DisplayName).HasMaxLength(UserProfile.DisplayNameMaxLength);
        builder.Property(p => p.RowVersion).IsRowVersion();
        builder.HasOne<ApplicationUser>().WithOne().HasForeignKey<UserProfile>(p => p.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class UserPreferencesConfiguration : IEntityTypeConfiguration<UserPreferences>
{
    public void Configure(EntityTypeBuilder<UserPreferences> builder)
    {
        builder.ToTable("UserPreferences", AppDbContext.ProfileSchema, t =>
        {
            t.HasCheckConstraint("CK_UserPreferences_Language", "[Language] IN ('bn','ar','en')");
            t.HasCheckConstraint(
                "CK_UserPreferences_DailyTaskLimit",
                $"[DailyTaskLimit] BETWEEN {UserPreferences.MinDailyTaskLimit} AND {UserPreferences.MaxDailyTaskLimit}");
            t.HasCheckConstraint(
                "CK_UserPreferences_TaskDuration",
                $"[PreferredTaskDurationMinutes] BETWEEN {UserPreferences.MinTaskDurationMinutes} AND {UserPreferences.MaxTaskDurationMinutes}");
            t.HasCheckConstraint(
                "CK_UserPreferences_QuietHours",
                "([QuietHoursStart] IS NULL AND [QuietHoursEnd] IS NULL) OR ([QuietHoursStart] IS NOT NULL AND [QuietHoursEnd] IS NOT NULL)");
            t.HasCheckConstraint("CK_UserPreferences_Latitude", "[Latitude] BETWEEN -90 AND 90");
            t.HasCheckConstraint("CK_UserPreferences_Longitude", "[Longitude] BETWEEN -180 AND 180");
        });
        // No database defaults on purpose: a store default would make EF skip
        // writing legitimate CLR-default values (e.g. latitude 0). Existing rows
        // are back-filled with Dhaka by the AddLocationAndOnboarding migration.
        builder.Property(p => p.LocationName).HasMaxLength(UserPreferences.LocationNameMaxLength);
        builder.Property(p => p.Latitude).HasPrecision(9, 6);
        builder.Property(p => p.Longitude).HasPrecision(9, 6);
        builder.HasKey(p => p.UserId);
        builder.Property(p => p.UserId).ValueGeneratedNever();
        builder.Property(p => p.Language).HasMaxLength(5).IsUnicode(false);
        builder.Property(p => p.TimeZoneId).HasMaxLength(64).IsUnicode(false);
        builder.Property(p => p.RowVersion).IsRowVersion();
        builder.HasOne<ApplicationUser>().WithOne().HasForeignKey<UserPreferences>(p => p.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class UserDeviceConfiguration : IEntityTypeConfiguration<UserDevice>
{
    public void Configure(EntityTypeBuilder<UserDevice> builder)
    {
        builder.ToTable("UserDevices", AppDbContext.IdentitySchema);
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id).ValueGeneratedNever();
        builder.Property(d => d.InstallId).HasMaxLength(UserDevice.InstallIdMaxLength).IsUnicode(false);
        builder.Property(d => d.Name).HasMaxLength(UserDevice.NameMaxLength);
        builder.HasIndex(d => new { d.UserId, d.InstallId }).IsUnique();
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(d => d.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("RefreshTokens", AppDbContext.IdentitySchema);
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).ValueGeneratedNever();
        builder.Property(t => t.TokenHash).HasMaxLength(RefreshToken.TokenHashLength).IsFixedLength().IsUnicode(false);
        builder.Property(t => t.RowVersion).IsRowVersion();
        builder.HasIndex(t => t.TokenHash).IsUnique();
        builder.HasIndex(t => t.FamilyId);
        builder.HasIndex(t => t.UserId);
        builder.Ignore(t => t.IsRevoked);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(t => t.UserId).OnDelete(DeleteBehavior.Cascade);

        // Devices are deleted with the user (cascade above); the token keeps no
        // second cascade path, so the device FK does not cascade.
        builder.HasOne<UserDevice>().WithMany().HasForeignKey(t => t.DeviceId).OnDelete(DeleteBehavior.NoAction);
    }
}
