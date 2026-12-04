using DeenCompanion.Domain.Content;
using DeenCompanion.Domain.Quran;
using DeenCompanion.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DeenCompanion.Infrastructure.Persistence.Configurations;

internal sealed class ContentVersionConfiguration : IEntityTypeConfiguration<ContentVersion>
{
    public void Configure(EntityTypeBuilder<ContentVersion> builder)
    {
        builder.ToTable("ContentVersions", AppDbContext.ContentSchema);
        builder.HasKey(v => v.Id);
        builder.Property(v => v.Id).ValueGeneratedNever();
        builder.Property(v => v.SourceKey).HasMaxLength(100).IsUnicode(false);
        builder.Property(v => v.Version).HasMaxLength(40).IsUnicode(false);
        builder.Property(v => v.Language).HasMaxLength(5).IsUnicode(false);
        builder.Property(v => v.Checksum).HasMaxLength(64).IsUnicode(false);
        foreach (var p in new[] { nameof(ContentVersion.Provider), nameof(ContentVersion.SourceName), nameof(ContentVersion.LicenseUrl),
                     nameof(ContentVersion.SourceUrl), nameof(ContentVersion.UpdatesUrl), nameof(ContentVersion.ReferenceScheme),
                     nameof(ContentVersion.ApprovedBy) })
        {
            builder.Property(p).HasMaxLength(ContentVersion.ShortMaxLength);
        }

        foreach (var p in new[] { nameof(ContentVersion.Edition), nameof(ContentVersion.License), nameof(ContentVersion.Attribution),
                     nameof(ContentVersion.DownloadUrl), nameof(ContentVersion.ApprovalNote) })
        {
            builder.Property(p).HasMaxLength(ContentVersion.LongMaxLength);
        }

        builder.Ignore(v => v.IsServableAsProduction);
        builder.HasIndex(v => new { v.SourceKey, v.Version }).IsUnique();
        builder.HasIndex(v => new { v.ContentType, v.Language, v.IsActive });
    }
}

internal sealed class QuranSurahConfiguration : IEntityTypeConfiguration<QuranSurah>
{
    public void Configure(EntityTypeBuilder<QuranSurah> builder)
    {
        builder.ToTable("QuranSurahs", AppDbContext.QuranSchema, t =>
        {
            t.HasCheckConstraint("CK_QuranSurahs_Number", "[Number] BETWEEN 1 AND 114");
            t.HasCheckConstraint("CK_QuranSurahs_AyahCount", "[AyahCount] >= 1");
        });
        builder.HasKey(s => new { s.TextVersionId, s.Number });
        builder.Property(s => s.ArabicName).HasMaxLength(60);
        builder.Property(s => s.TransliteratedName).HasMaxLength(60);
        builder.Property(s => s.EnglishName).HasMaxLength(100);
        builder.HasOne<ContentVersion>().WithMany().HasForeignKey(s => s.TextVersionId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class QuranAyahConfiguration : IEntityTypeConfiguration<QuranAyah>
{
    public void Configure(EntityTypeBuilder<QuranAyah> builder)
    {
        builder.ToTable("QuranAyahs", AppDbContext.QuranSchema, t =>
        {
            t.HasCheckConstraint("CK_QuranAyahs_Surah", "[SurahNumber] BETWEEN 1 AND 114");
            t.HasCheckConstraint("CK_QuranAyahs_Ayah", "[AyahNumber] >= 1");
        });
        builder.HasKey(a => new { a.TextVersionId, a.SurahNumber, a.AyahNumber });
        builder.Property(a => a.Bismillah).HasMaxLength(200);
        builder.HasOne<ContentVersion>().WithMany().HasForeignKey(a => a.TextVersionId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class QuranTranslationTextConfiguration : IEntityTypeConfiguration<QuranTranslationText>
{
    public void Configure(EntityTypeBuilder<QuranTranslationText> builder)
    {
        builder.ToTable("QuranTranslations", AppDbContext.QuranSchema, t =>
        {
            t.HasCheckConstraint("CK_QuranTranslations_Surah", "[SurahNumber] BETWEEN 1 AND 114");
            t.HasCheckConstraint("CK_QuranTranslations_Ayah", "[AyahNumber] >= 1");
        });
        builder.HasKey(t => new { t.TranslationVersionId, t.SurahNumber, t.AyahNumber });
        builder.HasOne<ContentVersion>().WithMany().HasForeignKey(t => t.TranslationVersionId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class QuranBookmarkConfiguration : IEntityTypeConfiguration<QuranBookmark>
{
    public void Configure(EntityTypeBuilder<QuranBookmark> builder)
    {
        builder.ToTable("QuranBookmarks", AppDbContext.QuranSchema, t =>
        {
            t.HasCheckConstraint("CK_QuranBookmarks_Surah", "[SurahNumber] BETWEEN 1 AND 114");
            t.HasCheckConstraint("CK_QuranBookmarks_Ayah", "[AyahNumber] >= 1");
        });
        builder.HasKey(b => b.Id);
        builder.Property(b => b.Id).ValueGeneratedNever();
        builder.Property(b => b.Note).HasMaxLength(QuranBookmark.NoteMaxLength);
        builder.HasIndex(b => new { b.UserId, b.SurahNumber, b.AyahNumber }).IsUnique();
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(b => b.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class QuranReadingSessionConfiguration : IEntityTypeConfiguration<QuranReadingSession>
{
    public void Configure(EntityTypeBuilder<QuranReadingSession> builder)
    {
        builder.ToTable("QuranReadingSessions", AppDbContext.QuranSchema, t =>
        {
            t.HasCheckConstraint("CK_QuranReadingSessions_Duration", $"[DurationSeconds] BETWEEN 0 AND {QuranReadingSession.MaxDurationSeconds}");
        });
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();
        builder.Property(s => s.RowVersion).IsRowVersion();
        builder.HasIndex(s => new { s.UserId, s.LastActivityAtUtc });
        builder.HasIndex(s => new { s.UserId, s.LocalDate });
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ContentVersion>().WithMany().HasForeignKey(s => s.TextVersionId).OnDelete(DeleteBehavior.Restrict);
    }
}
