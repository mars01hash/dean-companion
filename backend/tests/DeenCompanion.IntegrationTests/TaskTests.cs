using System.Net;
using System.Net.Http.Json;
using DeenCompanion.Domain.Prayer;
using DeenCompanion.Domain.Tasks;
using DeenCompanion.IntegrationTests.Infrastructure;
using DeenCompanion.Modules.Tasks;
using Microsoft.EntityFrameworkCore;

namespace DeenCompanion.IntegrationTests;

[Collection(ApiTestGroup.Name)]
public sealed class TaskTests(ApiFactory factory)
{
    private static readonly TaskCategory[] ReligiousCategories = [TaskCategory.Quran, TaskCategory.Zikr, TaskCategory.Dua, TaskCategory.Hadith];

    private readonly ApiClient _api = new(factory.CreateClient());

    private static DateOnly DhakaToday => UserCalendar.Today("Asia/Dhaka", DateTimeOffset.UtcNow);

    private async Task<TodayTasksDto> TodayAsync(string token)
    {
        using var response = await _api.SendAsync(HttpMethod.Get, "/api/v1/tasks/today", token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<TodayTasksDto>(ApiClient.Json))!;
    }

    private async Task<HttpResponseMessage> ActAsync(string token, Guid id, string action, object? body = null) =>
        await _api.SendAsync(HttpMethod.Post, $"/api/v1/tasks/{id}/{action}", token, body ?? (action == "complete" ? new { note = (string?)null } : null));

    private async Task SetPreferencesAsync(string token, string language = "en", int limit = 3, int duration = 5)
    {
        using var response = await _api.SendAsync(HttpMethod.Put, "/api/v1/users/me/preferences", token, new
        {
            language,
            themeMode = "System",
            timeZoneId = "Asia/Dhaka",
            location = new { name = "Dhaka, Bangladesh", latitude = 23.8103m, longitude = 90.4125m, source = "Default" },
            dailyTaskLimit = limit,
            preferredTaskDurationMinutes = duration,
            notificationsEnabled = false,
            quietHoursStart = (string?)null,
            quietHoursEnd = (string?)null,
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    /// <summary>Inserts tasks for past days directly (the API only ever generates today).</summary>
    private async Task SeedPastDaysAsync(Guid userId, int days, bool completeOne)
    {
        await factory.WithDbAsync(async db =>
        {
            var template = await db.TaskTemplates.Include(t => t.Translations)
                .FirstAsync(t => t.Key == "reflection.gratitude");
            for (var i = 1; i <= days; i++)
            {
                var date = DhakaToday.AddDays(-i);
                var task = new DailyTask(userId, date, template, 0, false, DateTimeOffset.UtcNow);
                if (completeOne && i == 1)
                {
                    task.Complete(date, CompletionMethod.SelfReported, null, DateTimeOffset.UtcNow);
                }

                db.DailyTasks.Add(task);
            }

            return await db.SaveChangesAsync();
        });
    }

    [Fact]
    public async Task Templates_are_seeded_with_drafts_kept_out_of_assignment()
    {
        var (approvedGeneric, draftReligious, approvedReligiousWithoutReviewer) = await factory.WithDbAsync(async db => (
            await db.TaskTemplates.CountAsync(t => t.ContentKind == TemplateContentKind.Generic && t.ReviewStatus == TemplateReviewStatus.Approved),
            await db.TaskTemplates.CountAsync(t => t.ContentKind == TemplateContentKind.Religious && t.ReviewStatus == TemplateReviewStatus.Draft),
            await db.TaskTemplates.CountAsync(t => t.ContentKind == TemplateContentKind.Religious && t.ReviewStatus == TemplateReviewStatus.Approved && t.ReviewedBy == null)));

        Assert.True(approvedGeneric >= 5);
        Assert.True(draftReligious >= 4);
        Assert.Equal(0, approvedReligiousWithoutReviewer);
    }

    [Fact]
    public async Task Today_generates_up_to_the_daily_limit_from_approved_templates_only()
    {
        var (_, auth) = await _api.RegisterAsync();

        var today = await TodayAsync(auth.AccessToken);

        Assert.Equal(DhakaToday, today.LocalDate);
        Assert.Equal(3, today.DailyTaskLimit);
        Assert.Equal(3, today.Tasks.Count);
        Assert.False(today.GentleRestart);
        Assert.All(today.Tasks, t =>
        {
            Assert.Equal(TaskDisplayStatus.Pending, t.Status);
            Assert.Null(t.VerificationStatus);
            Assert.Equal(GenerationSource.TemplateEngine, t.GenerationSource);
            Assert.DoesNotContain(t.Category, ReligiousCategories);
            Assert.True(t.DurationMinutes <= 5);
            Assert.Equal(1, t.TemplateVersion);
        });
        Assert.Equal(3, today.Tasks.Select(t => t.Category).Distinct().Count());
    }

    [Fact]
    public async Task Generation_is_idempotent_including_concurrent_calls()
    {
        var (_, auth) = await _api.RegisterAsync();

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ =>
            _api.SendAsync(HttpMethod.Get, "/api/v1/tasks/today", auth.AccessToken)));
        var sets = new List<HashSet<Guid>>();
        foreach (var response in responses)
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            sets.Add((await response.Content.ReadFromJsonAsync<TodayTasksDto>(ApiClient.Json))!.Tasks.Select(t => t.Id).ToHashSet());
            response.Dispose();
        }

        using var generate = await _api.SendAsync(HttpMethod.Post, "/api/v1/tasks/generate", auth.AccessToken);
        var afterGenerate = (await generate.Content.ReadFromJsonAsync<TodayTasksDto>(ApiClient.Json))!.Tasks.Select(t => t.Id).ToHashSet();

        Assert.All(sets, s => Assert.True(s.SetEquals(sets[0])));
        Assert.True(afterGenerate.SetEquals(sets[0]));
        Assert.Equal(3, await factory.WithDbAsync(db => db.DailyTasks.CountAsync(t => t.UserId == auth.UserId && t.LocalDate == DhakaToday)));
    }

    [Fact]
    public async Task Daily_limit_and_duration_preferences_are_respected()
    {
        var (_, auth) = await _api.RegisterAsync();
        await SetPreferencesAsync(auth.AccessToken, limit: 2, duration: 2);

        var today = await TodayAsync(auth.AccessToken);

        Assert.Equal(2, today.Tasks.Count);
        Assert.All(today.Tasks, t => Assert.True(t.DurationMinutes <= 2));
    }

    [Fact]
    public async Task Changing_the_limit_later_does_not_regenerate_today()
    {
        var (_, auth) = await _api.RegisterAsync();
        var first = await TodayAsync(auth.AccessToken);

        await SetPreferencesAsync(auth.AccessToken, limit: 6);
        var second = await TodayAsync(auth.AccessToken);

        Assert.Equal(first.Tasks.Select(t => t.Id), second.Tasks.Select(t => t.Id));
    }

    [Fact]
    public async Task Task_text_follows_the_user_language()
    {
        var (_, auth) = await _api.RegisterAsync(language: "bn");
        var bangla = await TodayAsync(auth.AccessToken);

        await SetPreferencesAsync(auth.AccessToken, language: "ar");
        var arabic = await TodayAsync(auth.AccessToken);

        Assert.All(bangla.Tasks, t => Assert.Equal("bn", t.Language));
        Assert.All(arabic.Tasks, t => Assert.Equal("ar", t.Language));
        Assert.Equal(bangla.Tasks.Select(t => t.Id), arabic.Tasks.Select(t => t.Id));
        Assert.NotEqual(bangla.Tasks[0].Title, arabic.Tasks[0].Title);
    }

    [Fact]
    public async Task Accept_language_header_selects_task_text_before_the_preference_is_saved()
    {
        var (_, auth) = await _api.RegisterAsync(language: "en");

        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri("/api/v1/tasks/today", UriKind.Relative));
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", auth.AccessToken);
        request.Headers.AcceptLanguage.ParseAdd("ar");
        using var response = await _api.Http.SendAsync(request);
        var arabic = (await response.Content.ReadFromJsonAsync<TodayTasksDto>(ApiClient.Json))!;

        using var unsupported = new HttpRequestMessage(HttpMethod.Get, new Uri("/api/v1/tasks/today", UriKind.Relative));
        unsupported.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", auth.AccessToken);
        unsupported.Headers.AcceptLanguage.ParseAdd("fr-FR");
        using var fallback = await _api.Http.SendAsync(unsupported);
        var english = (await fallback.Content.ReadFromJsonAsync<TodayTasksDto>(ApiClient.Json))!;

        Assert.All(arabic.Tasks, t => Assert.Equal("ar", t.Language));
        Assert.All(english.Tasks, t => Assert.Equal("en", t.Language)); // falls back to the saved preference
    }

    [Fact]
    public async Task Start_complete_and_skip_with_completion_separate_from_verification()
    {
        var (_, auth) = await _api.RegisterAsync();
        var tasks = (await TodayAsync(auth.AccessToken)).Tasks;

        using var start = await ActAsync(auth.AccessToken, tasks[0].Id, "start");
        var started = (await start.Content.ReadFromJsonAsync<DailyTaskDto>(ApiClient.Json))!;
        using var complete = await ActAsync(auth.AccessToken, tasks[0].Id, "complete", new { note = "Done after Asr" });
        var completed = (await complete.Content.ReadFromJsonAsync<DailyTaskDto>(ApiClient.Json))!;
        using var completeAgain = await ActAsync(auth.AccessToken, tasks[0].Id, "complete");
        using var skip = await ActAsync(auth.AccessToken, tasks[1].Id, "skip");
        var skipped = (await skip.Content.ReadFromJsonAsync<DailyTaskDto>(ApiClient.Json))!;

        Assert.Equal(TaskDisplayStatus.InProgress, started.Status);
        Assert.Null(started.VerificationStatus);
        Assert.Equal(TaskDisplayStatus.Completed, completed.Status);
        Assert.Equal(VerificationStatus.SelfReported, completed.VerificationStatus);
        Assert.Equal(CompletionMethod.SelfReported, completed.CompletionMethod);
        Assert.Equal("Done after Asr", completed.CompletionNote);
        Assert.NotNull(completed.CompletedAtUtc);
        Assert.Equal(HttpStatusCode.Conflict, completeAgain.StatusCode);
        Assert.Equal(TaskDisplayStatus.Skipped, skipped.Status);
        Assert.Null(skipped.VerificationStatus);

        var (completions, verifications) = await factory.WithDbAsync(async db => (
            await db.Set<TaskCompletion>().CountAsync(c => c.DailyTaskId == tasks[0].Id),
            await db.Set<TaskVerification>().CountAsync(v => v.DailyTaskId == tasks[0].Id && v.Status == VerificationStatus.SelfReported)));
        Assert.Equal(1, completions);
        Assert.Equal(1, verifications);
    }

    [Fact]
    public async Task Missed_tasks_do_not_carry_over_or_pile_up()
    {
        var (_, auth) = await _api.RegisterAsync();
        await SeedPastDaysAsync(auth.UserId, days: 2, completeOne: true);

        var today = await TodayAsync(auth.AccessToken);
        using var history = await _api.SendAsync(HttpMethod.Get,
            $"/api/v1/tasks/history?from={DhakaToday.AddDays(-2):yyyy-MM-dd}&to={DhakaToday:yyyy-MM-dd}", auth.AccessToken);
        var all = (await history.Content.ReadFromJsonAsync<List<DailyTaskDto>>(ApiClient.Json))!;
        var dayBefore = all.Single(t => t.LocalDate == DhakaToday.AddDays(-2));
        using var lateComplete = await ActAsync(auth.AccessToken, dayBefore.Id, "complete");

        Assert.Equal(3, today.Tasks.Count); // the normal limit: nothing added from earlier days
        Assert.All(today.Tasks, t => Assert.Equal(DhakaToday, t.LocalDate));
        Assert.Equal(TaskDisplayStatus.NotDone, dayBefore.Status);
        Assert.Equal(TaskDisplayStatus.Completed, all.Single(t => t.LocalDate == DhakaToday.AddDays(-1)).Status);
        Assert.Equal(HttpStatusCode.Conflict, lateComplete.StatusCode);
    }

    [Fact]
    public async Task Several_quiet_days_lead_to_a_lighter_gentle_restart_day()
    {
        var (_, auth) = await _api.RegisterAsync();
        await SeedPastDaysAsync(auth.UserId, days: 3, completeOne: false);

        var today = await TodayAsync(auth.AccessToken);

        Assert.True(today.GentleRestart);
        var only = Assert.Single(today.Tasks);
        Assert.Equal(TaskDifficulty.Easy, only.Difficulty);
    }

    [Fact]
    public async Task Users_cannot_see_or_change_each_others_tasks()
    {
        var (_, a) = await _api.RegisterAsync();
        var (_, b) = await _api.RegisterAsync();
        var taskA = (await TodayAsync(a.AccessToken)).Tasks[0];
        await TodayAsync(b.AccessToken);

        using var get = await _api.SendAsync(HttpMethod.Get, $"/api/v1/tasks/{taskA.Id}", b.AccessToken);
        using var complete = await ActAsync(b.AccessToken, taskA.Id, "complete");
        using var skip = await ActAsync(b.AccessToken, taskA.Id, "skip");
        using var historyB = await _api.SendAsync(HttpMethod.Get, $"/api/v1/tasks/history?from={DhakaToday:yyyy-MM-dd}&to={DhakaToday:yyyy-MM-dd}", b.AccessToken);

        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, complete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, skip.StatusCode);
        Assert.DoesNotContain((await historyB.Content.ReadFromJsonAsync<List<DailyTaskDto>>(ApiClient.Json))!, t => t.Id == taskA.Id);
        Assert.Equal(TaskDisplayStatus.Pending, (await TodayAsync(a.AccessToken)).Tasks.Single(t => t.Id == taskA.Id).Status);
    }

    [Fact]
    public async Task Task_endpoints_require_authentication_and_validate_input()
    {
        var (_, auth) = await _api.RegisterAsync();
        var task = (await TodayAsync(auth.AccessToken)).Tasks[0];

        using var anonymous = await _api.SendAsync(HttpMethod.Get, "/api/v1/tasks/today", null);
        using var longNote = await ActAsync(auth.AccessToken, task.Id, "complete", new { note = new string('x', 501) });
        using var badRange = await _api.SendAsync(HttpMethod.Get, "/api/v1/tasks/history?from=2026-01-01&to=2026-12-31", auth.AccessToken);
        using var badMonth = await _api.SendAsync(HttpMethod.Get, "/api/v1/tasks/calendar?year=2026&month=0", auth.AccessToken);

        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, longNote.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, badRange.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, badMonth.StatusCode);
    }

    [Fact]
    public async Task Calendar_counts_elapsed_days()
    {
        var (_, auth) = await _api.RegisterAsync();
        var tasks = (await TodayAsync(auth.AccessToken)).Tasks;
        using var done = await ActAsync(auth.AccessToken, tasks[0].Id, "complete");

        using var response = await _api.SendAsync(HttpMethod.Get, $"/api/v1/tasks/calendar?year={DhakaToday.Year}&month={DhakaToday.Month}", auth.AccessToken);
        var calendar = (await response.Content.ReadFromJsonAsync<TaskCalendarDto>(ApiClient.Json))!;

        var todayRow = calendar.Days.Single(d => d.LocalDate == DhakaToday);
        Assert.Equal(3, todayRow.Assigned);
        Assert.Equal(1, todayRow.Completed);
        Assert.Equal(0, todayRow.NotDone);
        Assert.Equal(DhakaToday.Day, calendar.Days.Count); // no future days
    }
}
