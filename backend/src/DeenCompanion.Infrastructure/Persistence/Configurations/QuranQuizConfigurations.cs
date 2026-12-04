using DeenCompanion.Domain.Content;
using DeenCompanion.Domain.Quran;
using DeenCompanion.Domain.Tasks;
using DeenCompanion.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DeenCompanion.Infrastructure.Persistence.Configurations;

internal sealed class QuranQuizQuestionConfiguration : IEntityTypeConfiguration<QuranQuizQuestion>
{
    public void Configure(EntityTypeBuilder<QuranQuizQuestion> builder)
    {
        builder.ToTable("QuranQuizQuestions", AppDbContext.QuranSchema, t =>
        {
            t.HasCheckConstraint("CK_QuranQuizQuestions_Range", "[Surah] BETWEEN 1 AND 114 AND [AyahFrom] >= 1 AND [AyahTo] >= [AyahFrom]");
            // An approved bank question always names its reviewer.
            t.HasCheckConstraint("CK_QuranQuizQuestions_Approval", "NOT ([Status] = 'Approved' AND [ReviewedBy] IS NULL)");
        });
        builder.HasKey(q => q.Id);
        builder.Property(q => q.Id).ValueGeneratedNever();
        builder.Property(q => q.Language).HasMaxLength(5).IsUnicode(false);
        builder.Property(q => q.PromptKey).HasMaxLength(QuranQuizQuestion.PromptKeyMaxLength).IsUnicode(false);
        builder.Property(q => q.PromptText).HasMaxLength(QuranQuizQuestion.PromptTextMaxLength);
        builder.Property(q => q.SourceKey).HasMaxLength(QuranQuizQuestion.KeyMaxLength).IsUnicode(false);
        builder.Property(q => q.ReviewedBy).HasMaxLength(QuranQuizQuestion.ReviewerMaxLength);
        builder.Property(q => q.Explanation).HasMaxLength(QuranQuizQuestion.ExplanationMaxLength);
        builder.Ignore(q => q.Subject);
        builder.Ignore(q => q.IsScored);
        builder.Ignore(q => q.IsServable);
        builder.Ignore(q => q.CorrectOptionId);
        builder.HasIndex(q => new { q.Provenance, q.Status, q.Surah, q.Language });
        builder.HasMany(q => q.Options).WithOne().HasForeignKey(o => o.QuestionId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(q => q.Options).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasOne<ContentVersion>().WithMany().HasForeignKey(q => q.TextVersionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ContentVersion>().WithMany().HasForeignKey(q => q.TranslationVersionId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class QuranQuizOptionConfiguration : IEntityTypeConfiguration<QuranQuizOption>
{
    public void Configure(EntityTypeBuilder<QuranQuizOption> builder)
    {
        builder.ToTable("QuranQuizOptions", AppDbContext.QuranSchema);
        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id).ValueGeneratedNever();
        builder.HasIndex(o => new { o.QuestionId, o.Position }).IsUnique();
    }
}

internal sealed class QuranQuizAttemptConfiguration : IEntityTypeConfiguration<QuranQuizAttempt>
{
    public void Configure(EntityTypeBuilder<QuranQuizAttempt> builder)
    {
        builder.ToTable("QuranQuizAttempts", AppDbContext.QuranSchema, t =>
        {
            t.HasCheckConstraint("CK_QuranQuizAttempts_Range",
                $"[Surah] BETWEEN 1 AND 114 AND [AyahFrom] >= 1 AND [AyahTo] >= [AyahFrom] AND [AyahTo] - [AyahFrom] < {QuranQuizAttempt.MaxAyahs}");
            t.HasCheckConstraint("CK_QuranQuizAttempts_Score", "[CorrectCount] IS NULL OR ([CorrectCount] >= 0 AND [CorrectCount] <= [ScoredCount])");
        });
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedNever();
        builder.Property(a => a.Language).HasMaxLength(5).IsUnicode(false);
        builder.Property(a => a.RowVersion).IsRowVersion();
        builder.Ignore(a => a.Range);
        builder.HasIndex(a => new { a.UserId, a.CreatedAtUtc });
        // At most one quiz per task: retries return the same attempt.
        builder.HasIndex(a => a.DailyTaskId).IsUnique().HasFilter("[DailyTaskId] IS NOT NULL");
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(a => a.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<DailyTask>().WithMany().HasForeignKey(a => a.DailyTaskId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<ContentVersion>().WithMany().HasForeignKey(a => a.TextVersionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ContentVersion>().WithMany().HasForeignKey(a => a.TranslationVersionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(a => a.Answers).WithOne().HasForeignKey(x => x.AttemptId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(a => a.Answers).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class QuranQuizAnswerConfiguration : IEntityTypeConfiguration<QuranQuizAnswer>
{
    public void Configure(EntityTypeBuilder<QuranQuizAnswer> builder)
    {
        builder.ToTable("QuranQuizAnswers", AppDbContext.QuranSchema);
        builder.HasKey(a => new { a.AttemptId, a.QuestionId });
        builder.Property(a => a.TextAnswer).HasMaxLength(QuranQuizAnswer.TextMaxLength);
        builder.HasIndex(a => new { a.AttemptId, a.Position }).IsUnique();
        builder.HasOne<QuranQuizQuestion>().WithMany().HasForeignKey(a => a.QuestionId).OnDelete(DeleteBehavior.Restrict);
    }
}
