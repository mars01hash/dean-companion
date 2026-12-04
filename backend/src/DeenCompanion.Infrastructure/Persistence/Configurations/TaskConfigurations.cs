using DeenCompanion.Domain.Tasks;
using DeenCompanion.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DeenCompanion.Infrastructure.Persistence.Configurations;

internal sealed class TaskTemplateConfiguration : IEntityTypeConfiguration<TaskTemplate>
{
    public void Configure(EntityTypeBuilder<TaskTemplate> builder)
    {
        builder.ToTable("TaskTemplates", AppDbContext.TasksSchema, t =>
        {
            t.HasCheckConstraint("CK_TaskTemplates_Duration", "[DurationMinutes] BETWEEN 1 AND 60");
            // Religious templates cannot be approved without a named reviewer (D-048).
            t.HasCheckConstraint(
                "CK_TaskTemplates_ReligiousApproval",
                "NOT ([ContentKind] = 'Religious' AND [ReviewStatus] = 'Approved' AND [ReviewedBy] IS NULL)");
        });
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).ValueGeneratedNever();
        builder.Property(t => t.Key).HasMaxLength(TaskTemplate.KeyMaxLength).IsUnicode(false);
        builder.HasIndex(t => t.Key).IsUnique();
        builder.Property(t => t.ContentReference).HasMaxLength(TaskTemplate.ContentReferenceMaxLength);
        builder.Property(t => t.ReviewedBy).HasMaxLength(TaskTemplate.ReviewerMaxLength);
        builder.Property(t => t.ReviewNote).HasMaxLength(TaskTemplate.ReviewNoteMaxLength);
        builder.Ignore(t => t.IsAssignable);
        builder.HasMany(t => t.Translations).WithOne().HasForeignKey(x => x.TemplateId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(t => t.Translations).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class TaskTemplateTranslationConfiguration : IEntityTypeConfiguration<TaskTemplateTranslation>
{
    public void Configure(EntityTypeBuilder<TaskTemplateTranslation> builder)
    {
        builder.ToTable("TaskTemplateTranslations", AppDbContext.TasksSchema);
        builder.HasKey(t => new { t.TemplateId, t.Language });
        builder.Property(t => t.Language).HasMaxLength(5).IsUnicode(false);
        builder.Property(t => t.Title).HasMaxLength(TaskTemplateTranslation.TitleMaxLength);
        builder.Property(t => t.Instructions).HasMaxLength(TaskTemplateTranslation.InstructionsMaxLength);
    }
}

internal sealed class DailyTaskConfiguration : IEntityTypeConfiguration<DailyTask>
{
    public void Configure(EntityTypeBuilder<DailyTask> builder)
    {
        builder.ToTable("DailyTasks", AppDbContext.TasksSchema);
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).ValueGeneratedNever();
        builder.Property(t => t.RowVersion).IsRowVersion();
        builder.Ignore(t => t.IsOpen);
        builder.Property(t => t.ContentReference).HasMaxLength(TaskTemplate.ContentReferenceMaxLength);
        // A template is assigned at most once per user and day; generation is idempotent.
        builder.HasIndex(t => new { t.UserId, t.LocalDate, t.TemplateId }).IsUnique();
        builder.HasIndex(t => new { t.UserId, t.LocalDate });
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(t => t.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<TaskTemplate>().WithMany().HasForeignKey(t => t.TemplateId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(t => t.Completion).WithOne().HasForeignKey<TaskCompletion>(c => c.DailyTaskId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(t => t.Verification).WithOne().HasForeignKey<TaskVerification>(v => v.DailyTaskId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class TaskCompletionConfiguration : IEntityTypeConfiguration<TaskCompletion>
{
    public void Configure(EntityTypeBuilder<TaskCompletion> builder)
    {
        builder.ToTable("TaskCompletions", AppDbContext.TasksSchema);
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();
        builder.Property(c => c.Note).HasMaxLength(TaskCompletion.NoteMaxLength);
        builder.HasIndex(c => c.DailyTaskId).IsUnique();
    }
}

internal sealed class TaskVerificationConfiguration : IEntityTypeConfiguration<TaskVerification>
{
    public void Configure(EntityTypeBuilder<TaskVerification> builder)
    {
        builder.ToTable("TaskVerifications", AppDbContext.TasksSchema);
        builder.HasKey(v => v.Id);
        builder.Property(v => v.Id).ValueGeneratedNever();
        builder.HasIndex(v => v.DailyTaskId).IsUnique();
    }
}
