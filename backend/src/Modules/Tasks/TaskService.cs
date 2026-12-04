using DeenCompanion.Domain.Content;
using DeenCompanion.Domain.Prayer;
using DeenCompanion.Domain.Quran;
using DeenCompanion.Domain.Tasks;
using DeenCompanion.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DeenCompanion.Modules.Tasks;

/// <summary>Daily task generation and queries for one user.</summary>
public sealed class TaskService(AppDbContext db, TimeProvider time)
{
    public sealed record UserDay(DateOnly Today, string Language, int DailyTaskLimit, int PreferredDuration);

    public DateTimeOffset UtcNow => time.GetUtcNow();

    public async Task<UserDay> GetUserDayAsync(Guid userId, CancellationToken ct)
    {
        var prefs = await db.UserPreferences.AsNoTracking().SingleAsync(p => p.UserId == userId, ct);
        return new UserDay(UserCalendar.Today(prefs.TimeZoneId, time.GetUtcNow()), prefs.Language, prefs.DailyTaskLimit, prefs.PreferredTaskDurationMinutes);
    }

    /// <summary>
    /// Returns today's tasks, generating them first if needed. Generation runs
    /// once per user and local date: later calls (or a later change of the
    /// daily limit) never add or replace tasks for that day.
    /// </summary>
    public async Task<(UserDay Day, List<DailyTask> Tasks)> GetOrGenerateTodayAsync(Guid userId, CancellationToken ct)
    {
        var day = await GetUserDayAsync(userId, ct);
        var tasks = await LoadDayAsync(userId, day.Today, ct);
        if (tasks.Count > 0)
        {
            return (day, tasks);
        }

        var templates = await db.TaskTemplates.Include(t => t.Translations).AsNoTracking().ToListAsync(ct);
        var yesterday = day.Today.AddDays(-1);
        var yesterdayIds = (await db.DailyTasks
                .Where(t => t.UserId == userId && t.LocalDate == yesterday)
                .Select(t => t.TemplateId)
                .ToListAsync(ct))
            .ToHashSet();

        var selection = TaskSelector.Select(
            templates, userId, day.Today, day.DailyTaskLimit, day.PreferredDuration, yesterdayIds,
            await NeedsGentleRestartAsync(userId, day.Today, ct));

        var now = time.GetUtcNow();
        var created = new List<DailyTask>();
        for (var index = 0; index < selection.Templates.Count; index++)
        {
            var template = selection.Templates[index];
            string? assigned = null;
            if (QuranRange.TryParseNextPassageRule(template.ContentReference, out var length))
            {
                // The exact ayahs are fixed at assignment so the quiz can be tied to them.
                assigned = (await NextQuranPassageAsync(userId, length, ct))?.ToReference();
                if (assigned is null)
                {
                    continue; // no approved Quran text: never assign a passage that cannot be shown
                }
            }

            created.Add(new DailyTask(userId, day.Today, template, index, selection.GentleRestart, now, assigned));
        }

        if (created.Count == 0)
        {
            return (day, []);
        }

        db.DailyTasks.AddRange(created);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // A concurrent request generated the same (deterministic) set first.
            db.ChangeTracker.Clear();
        }

        return (day, await LoadDayAsync(userId, day.Today, ct));
    }

    /// <summary>
    /// True when each of the last <see cref="TaskSelector.GentleRestartAfterDays"/> days had
    /// tasks and none were completed: the next day is lighter instead of heavier.
    /// </summary>
    public async Task<bool> NeedsGentleRestartAsync(Guid userId, DateOnly today, CancellationToken ct)
    {
        var from = today.AddDays(-TaskSelector.GentleRestartAfterDays);
        var recent = await db.DailyTasks.AsNoTracking()
            .Where(t => t.UserId == userId && t.LocalDate >= from && t.LocalDate < today)
            .Select(t => new { t.LocalDate, t.Status })
            .ToListAsync(ct);
        var days = recent.GroupBy(t => t.LocalDate).ToList();
        return days.Count == TaskSelector.GentleRestartAfterDays
               && days.All(d => d.All(t => t.Status != DailyTaskStatus.Completed));
    }

    /// <summary>
    /// The passage after the user's most recent Quran position — the later of
    /// the last app-recorded reading and the last submitted quiz — or 1:1.
    /// </summary>
    public async Task<QuranRange?> NextQuranPassageAsync(Guid userId, int length, CancellationToken ct)
    {
        var text = await db.ContentVersions.AsNoTracking().SingleOrDefaultAsync(v => v.ContentType == ContentType.QuranText && v.IsActive, ct);
        if (text is null)
        {
            return null;
        }

        var counts = await db.QuranSurahs.AsNoTracking().Where(s => s.TextVersionId == text.Id).ToDictionaryAsync(s => s.Number, s => s.AyahCount, ct);
        var session = await db.QuranReadingSessions.AsNoTracking()
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.LastActivityAtUtc)
            .Select(s => new { s.EndSurah, s.EndAyah, At = s.LastActivityAtUtc })
            .FirstOrDefaultAsync(ct);
        var quiz = await db.QuranQuizAttempts.AsNoTracking()
            .Where(a => a.UserId == userId && a.SubmittedAtUtc != null)
            .OrderByDescending(a => a.SubmittedAtUtc)
            .Select(a => new { a.Surah, a.AyahTo, At = a.SubmittedAtUtc!.Value })
            .FirstOrDefaultAsync(ct);

        (int Surah, int Ayah)? last = (session, quiz) switch
        {
            (null, null) => null,
            (not null, null) => (session.EndSurah, session.EndAyah),
            (null, not null) => (quiz.Surah, quiz.AyahTo),
            _ => session!.At >= quiz!.At ? (session.EndSurah, session.EndAyah) : (quiz.Surah, quiz.AyahTo),
        };
        return QuranRange.NextPassage(last, length, n => counts[n]);
    }

    public Task<List<DailyTask>> LoadDayAsync(Guid userId, DateOnly date, CancellationToken ct) => LoadRangeAsync(userId, date, date, ct);

    public Task<List<DailyTask>> LoadRangeAsync(Guid userId, DateOnly from, DateOnly to, CancellationToken ct) =>
        db.DailyTasks
            .Include(t => t.Completion)
            .Include(t => t.Verification)
            .Where(t => t.UserId == userId && t.LocalDate >= from && t.LocalDate <= to)
            .OrderByDescending(t => t.LocalDate).ThenBy(t => t.SortOrder)
            .ToListAsync(ct);

    public async Task<Dictionary<Guid, TaskTemplate>> TemplatesForAsync(IEnumerable<DailyTask> tasks, CancellationToken ct)
    {
        var ids = tasks.Select(t => t.TemplateId).Distinct().ToList();
        return await db.TaskTemplates.Include(t => t.Translations).AsNoTracking()
            .Where(t => ids.Contains(t.Id))
            .ToDictionaryAsync(t => t.Id, ct);
    }

    public static TaskDisplayStatus DisplayStatus(DailyTask task, DateOnly today) => task.Status switch
    {
        DailyTaskStatus.Completed => TaskDisplayStatus.Completed,
        DailyTaskStatus.Skipped => TaskDisplayStatus.Skipped,
        _ when task.LocalDate < today => TaskDisplayStatus.NotDone,
        DailyTaskStatus.InProgress => TaskDisplayStatus.InProgress,
        _ => TaskDisplayStatus.Pending,
    };

    public static DailyTaskDto ToDto(DailyTask task, TaskTemplate template, string language, DateOnly today)
    {
        var text = template.TextFor(language);
        return new DailyTaskDto(
            task.Id,
            task.LocalDate,
            template.Key,
            task.TemplateVersion,
            task.Category,
            template.TaskType,
            task.CompletionMethod,
            task.DurationMinutes,
            template.Difficulty,
            template.ScheduledWindow,
            task.ContentReference ?? template.ContentReference,
            text.Title,
            text.Instructions,
            text.Language,
            DisplayStatus(task, today),
            task.Verification?.Status,
            task.GenerationSource,
            task.StartedAtUtc,
            task.Completion?.CompletedAtUtc,
            task.Completion?.Note,
            task.Verification is { } v
                ? new TaskVerificationDto(v.Status, v.Method, v.RecordedAtUtc, v.QuizAttemptId, v.QuizCorrect, v.QuizScored, v.ReadingRecorded, v.SelfReportedReading)
                : null);
    }
}
