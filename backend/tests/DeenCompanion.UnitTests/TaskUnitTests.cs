using DeenCompanion.Domain.Tasks;
using DeenCompanion.Modules.Tasks;

namespace DeenCompanion.UnitTests;

internal static class TemplateFactory
{
    private static readonly DateTimeOffset Now = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);

    public static TaskTemplate Make(
        string key,
        TaskCategory category = TaskCategory.Reflection,
        int duration = 3,
        TemplateContentKind kind = TemplateContentKind.Generic,
        TemplateReviewStatus status = TemplateReviewStatus.Approved,
        string? reviewer = null,
        TaskDifficulty difficulty = TaskDifficulty.Easy)
    {
        var template = new TaskTemplate(key, Now);
        template.ApplyVersion(
            new TaskTemplateDefinition(
                key, 1, category, TaskType.Action, CompletionMethod.SelfReported, duration, difficulty, ScheduledWindow.Anytime,
                null, kind, status, reviewer, null,
                new Dictionary<string, TaskText>
                {
                    ["en"] = new($"Title {key}", $"Do {key}"),
                    ["bn"] = new($"শিরোনাম {key}", $"করুন {key}"),
                }),
            Now);
        return template;
    }
}

public sealed class TaskSelectorTests
{
    private static readonly Guid User = Guid.Parse("11111111-2222-3333-4444-555555555555");
    private static readonly DateOnly Day = new(2026, 12, 5);
    private static readonly HashSet<Guid> NoneYesterday = [];

    private static List<TaskTemplate> Pool() =>
    [
        TemplateFactory.Make("reflection.a", TaskCategory.Reflection, 3),
        TemplateFactory.Make("reflection.b", TaskCategory.Reflection, 5),
        TemplateFactory.Make("character.a", TaskCategory.Character, 2),
        TemplateFactory.Make("family.a", TaskCategory.Family, 5),
        TemplateFactory.Make("family.long", TaskCategory.Family, 15, difficulty: TaskDifficulty.Moderate),
        TemplateFactory.Make("quran.draft", TaskCategory.Quran, 5, TemplateContentKind.Religious, TemplateReviewStatus.Draft),
        TemplateFactory.Make("zikr.no-reviewer", TaskCategory.Zikr, 5, TemplateContentKind.Religious, TemplateReviewStatus.Approved),
    ];

    [Fact]
    public void Draft_and_unreviewed_religious_templates_are_never_selected()
    {
        var selection = TaskSelector.Select(Pool(), User, Day, 10, 60, NoneYesterday, false);

        Assert.DoesNotContain(selection.Templates, t => t.Key is "quran.draft" or "zikr.no-reviewer");
        Assert.All(selection.Templates, t => Assert.True(t.IsAssignable));
    }

    [Fact]
    public void Religious_template_with_named_reviewer_and_approval_is_assignable()
    {
        var reviewed = TemplateFactory.Make("dua.reviewed", TaskCategory.Dua, 3, TemplateContentKind.Religious, TemplateReviewStatus.Approved, "Qualified Reviewer");

        Assert.True(reviewed.IsAssignable);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void Respects_the_daily_limit(int limit)
    {
        Assert.Equal(limit, TaskSelector.Select(Pool(), User, Day, limit, 60, NoneYesterday, false).Templates.Count);
    }

    [Fact]
    public void Never_pads_beyond_the_available_templates()
    {
        var selection = TaskSelector.Select(Pool(), User, Day, 10, 60, NoneYesterday, false);

        Assert.Equal(5, selection.Templates.Count); // 5 assignable templates
    }

    [Fact]
    public void Respects_preferred_duration_and_falls_back_to_the_shortest()
    {
        var fitting = TaskSelector.Select(Pool(), User, Day, 10, 3, NoneYesterday, false);
        var tooShort = TaskSelector.Select(Pool(), User, Day, 10, 1, NoneYesterday, false);

        Assert.All(fitting.Templates, t => Assert.True(t.DurationMinutes <= 3));
        Assert.Equal(["character.a"], tooShort.Templates.Select(t => t.Key));
    }

    [Fact]
    public void Is_deterministic_for_the_same_user_and_date()
    {
        var a = TaskSelector.Select(Pool(), User, Day, 3, 60, NoneYesterday, false).Templates.Select(t => t.Key);
        var b = TaskSelector.Select(Pool(), User, Day, 3, 60, NoneYesterday, false).Templates.Select(t => t.Key);

        Assert.Equal(a, b);
    }

    [Fact]
    public void Prefers_one_task_per_category()
    {
        var selection = TaskSelector.Select(Pool(), User, Day, 3, 60, NoneYesterday, false);

        Assert.Equal(3, selection.Templates.Select(t => t.Category).Distinct().Count());
    }

    [Fact]
    public void Avoids_yesterdays_templates_when_others_are_available()
    {
        var pool = Pool();
        var yesterday = pool.Where(t => t.Key is "reflection.a" or "character.a").Select(t => t.Id).ToHashSet();

        var selection = TaskSelector.Select(pool, User, Day, 2, 60, yesterday, false);

        Assert.DoesNotContain(selection.Templates, t => yesterday.Contains(t.Id));
    }

    [Fact]
    public void Gentle_restart_gives_one_short_easy_task()
    {
        var selection = TaskSelector.Select(Pool(), User, Day, 5, 60, NoneYesterday, gentleRestart: true);

        var only = Assert.Single(selection.Templates);
        Assert.Equal(TaskDifficulty.Easy, only.Difficulty);
        Assert.Equal(2, only.DurationMinutes);
        Assert.True(selection.GentleRestart);
    }

    [Fact]
    public void Rank_is_stable()
    {
        Assert.Equal(TaskSelector.Rank(User, Day, "x"), TaskSelector.Rank(User, Day, "x"));
        Assert.NotEqual(TaskSelector.Rank(User, Day, "x"), TaskSelector.Rank(User, Day.AddDays(1), "x"));
    }
}

public sealed class DailyTaskTests
{
    private static readonly DateOnly Today = new(2026, 12, 5);
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 6, 0, 0, TimeSpan.Zero);

    private static DailyTask NewTask(DateOnly? date = null) =>
        new(Guid.NewGuid(), date ?? Today, TemplateFactory.Make("reflection.a"), 0, false, Now);

    [Fact]
    public void Completion_and_verification_are_recorded_separately()
    {
        var task = NewTask();
        Assert.Null(task.Verification);

        task.Complete(Today, CompletionMethod.SelfReported, "  felt good ", Now);

        Assert.Equal(DailyTaskStatus.Completed, task.Status);
        Assert.Equal(CompletionMethod.SelfReported, task.Completion!.Method);
        Assert.Equal("felt good", task.Completion.Note);
        Assert.Equal(VerificationStatus.SelfReported, task.Verification!.Status);
        Assert.NotEqual(VerificationStatus.Verified, task.Verification.Status);
    }

    [Fact]
    public void Only_self_reported_completion_exists_for_now()
    {
        Assert.Throws<InvalidOperationException>(() => NewTask().Complete(Today, CompletionMethod.QuizBased, null, Now));
    }

    [Fact]
    public void Past_days_cannot_be_changed_no_backlog()
    {
        var yesterday = NewTask(Today.AddDays(-1));

        Assert.Throws<TaskNotActionableException>(() => yesterday.Complete(Today, CompletionMethod.SelfReported, null, Now));
        Assert.Throws<TaskNotActionableException>(() => yesterday.Start(Today, Now));
        Assert.Equal(TaskDisplayStatus.NotDone, TaskService.DisplayStatus(yesterday, Today));
    }

    [Fact]
    public void Finished_tasks_cannot_be_changed_again()
    {
        var task = NewTask();
        task.Skip(Today, Now);

        Assert.Throws<TaskNotActionableException>(() => task.Complete(Today, CompletionMethod.SelfReported, null, Now));
        Assert.Equal(TaskDisplayStatus.Skipped, TaskService.DisplayStatus(task, Today));
    }

    [Fact]
    public void Draft_templates_cannot_be_assigned()
    {
        var draft = TemplateFactory.Make("quran.draft", TaskCategory.Quran, kind: TemplateContentKind.Religious, status: TemplateReviewStatus.Draft);

        Assert.Throws<InvalidOperationException>(() => new DailyTask(Guid.NewGuid(), Today, draft, 0, false, Now));
    }
}

public sealed class TaskTemplateTests
{
    [Fact]
    public void Only_a_newer_version_is_applied_and_language_falls_back_to_english()
    {
        var template = TemplateFactory.Make("reflection.a");
        var definition = new TaskTemplateDefinition(
            "reflection.a", 1, TaskCategory.Family, TaskType.Action, CompletionMethod.SelfReported, 9, TaskDifficulty.Easy,
            ScheduledWindow.Anytime, null, TemplateContentKind.Generic, TemplateReviewStatus.Approved, null, null,
            new Dictionary<string, TaskText> { ["en"] = new("Changed", "Changed") });

        Assert.False(template.ApplyVersion(definition, DateTimeOffset.UtcNow));
        Assert.True(template.ApplyVersion(definition with { Version = 2 }, DateTimeOffset.UtcNow));
        Assert.Equal(TaskCategory.Family, template.Category);
        Assert.Equal("en", template.TextFor("ar").Language);
        Assert.Equal("bn", template.TextFor("bn").Language);
    }
}

public sealed class SeedFileTests
{
    private static readonly IReadOnlyList<TaskTemplateDefinition> Seed = TaskTemplateSeeder.Load(TaskTemplateSeeder.DefaultPath);

    [Fact]
    public void Every_template_has_bangla_arabic_and_english_text()
    {
        Assert.All(Seed, t => Assert.True(
            t.Translations.ContainsKey("en") && t.Translations.ContainsKey("bn") && t.Translations.ContainsKey("ar"),
            $"{t.Key} is missing a language"));
    }

    [Fact]
    public void Religious_templates_are_not_approved_without_a_named_reviewer()
    {
        Assert.All(
            Seed.Where(t => t.ContentKind == TemplateContentKind.Religious),
            t => Assert.True(t.ReviewStatus != TemplateReviewStatus.Approved || !string.IsNullOrWhiteSpace(t.ReviewedBy), t.Key));
    }

    [Fact]
    public void Approved_templates_document_why_and_stay_small()
    {
        Assert.All(Seed.Where(t => t.ReviewStatus == TemplateReviewStatus.Approved), t =>
        {
            Assert.False(string.IsNullOrWhiteSpace(t.ReviewNote), t.Key);
            Assert.InRange(t.DurationMinutes, 1, 15);
        });
        Assert.True(Seed.Count(t => t.ReviewStatus == TemplateReviewStatus.Approved) >= 5);
    }
}
