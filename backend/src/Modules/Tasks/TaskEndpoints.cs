using DeenCompanion.Application.Common;
using DeenCompanion.Application.Common.Http;
using DeenCompanion.Domain.Tasks;
using DeenCompanion.Infrastructure.Persistence;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DeenCompanion.Modules.Tasks;

public static class TaskEndpoints
{
    public const int MaxRangeDays = 62;

    public static RouteGroupBuilder MapTaskEndpoints(this RouteGroupBuilder v1)
    {
        ArgumentNullException.ThrowIfNull(v1);
        var tasks = v1.MapGroup("/tasks").WithTags("Tasks").RequireAuthorization();

        tasks.MapGet("/today", GetTodayAsync)
            .WithName("GetTodayTasks")
            .WithSummary("Today's tasks in the user's language (generated once per local day if needed)")
            .Produces<TodayTasksDto>();

        tasks.MapPost("/generate", GenerateAsync)
            .WithName("GenerateTasks")
            .WithSummary("Generate today's tasks (idempotent: returns the existing set if already generated)")
            .Produces<TodayTasksDto>();

        tasks.MapGet("/{id:guid}", GetTaskAsync)
            .WithName("GetTask")
            .Produces<DailyTaskDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        tasks.MapPost("/{id:guid}/start", (Guid id, HttpRequest request, ICurrentUser user, AppDbContext db, TaskService service, CancellationToken ct) =>
                ChangeAsync(id, request, user, db, service, (task, today, now) => task.Start(today, now), ct))
            .WithName("StartTask")
            .Produces<DailyTaskDto>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        tasks.MapPost("/{id:guid}/complete", (Guid id, CompleteTaskRequest body, HttpRequest request, ICurrentUser user, AppDbContext db, TaskService service, CancellationToken ct) =>
                ChangeAsync(id, request, user, db, service, (task, today, now) => task.Complete(today, CompletionMethod.SelfReported, body.Note, now), ct))
            .WithName("CompleteTask")
            .WithSummary("Mark a task done (self-reported; verification is recorded separately as SelfReported)")
            .WithValidation<CompleteTaskRequest>()
            .Produces<DailyTaskDto>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        tasks.MapPost("/{id:guid}/skip", (Guid id, HttpRequest request, ICurrentUser user, AppDbContext db, TaskService service, CancellationToken ct) =>
                ChangeAsync(id, request, user, db, service, (task, today, now) => task.Skip(today, now), ct))
            .WithName("SkipTask")
            .WithSummary("Skip a task for today (no penalty, nothing carried over)")
            .Produces<DailyTaskDto>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        tasks.MapGet("/history", GetHistoryAsync)
            .WithName("GetTaskHistory")
            .WithSummary("Past and present tasks for a date range (max 62 days)")
            .Produces<IReadOnlyList<DailyTaskDto>>()
            .ProducesValidationProblem();

        tasks.MapGet("/calendar", GetCalendarAsync)
            .WithName("GetTaskCalendar")
            .WithSummary("Per-day counts for one month (elapsed days only)")
            .Produces<TaskCalendarDto>()
            .ProducesValidationProblem();

        return v1;
    }

    internal static async Task<IResult> GetTodayAsync(HttpRequest request, ICurrentUser user, TaskService service, CancellationToken ct)
    {
        var (day, tasks) = await service.GetOrGenerateTodayAsync(user.UserId, ct);
        return Results.Ok(await ToTodayDtoAsync(service, day with { Language = RequestLanguage.Resolve(request, day.Language) }, tasks, ct));
    }

    internal static Task<IResult> GenerateAsync(HttpRequest request, ICurrentUser user, TaskService service, CancellationToken ct) =>
        GetTodayAsync(request, user, service, ct);

    internal static async Task<IResult> GetTaskAsync(Guid id, HttpRequest request, ICurrentUser user, AppDbContext db, TaskService service, CancellationToken ct)
    {
        var task = await db.DailyTasks.Include(t => t.Completion).Include(t => t.Verification)
            .SingleOrDefaultAsync(t => t.Id == id && t.UserId == user.UserId, ct);
        if (task is null)
        {
            return Results.NotFound();
        }

        var day = await service.GetUserDayAsync(user.UserId, ct);
        var templates = await service.TemplatesForAsync([task], ct);
        return Results.Ok(TaskService.ToDto(task, templates[task.TemplateId], RequestLanguage.Resolve(request, day.Language), day.Today));
    }

    private static async Task<IResult> ChangeAsync(
        Guid id, HttpRequest request, ICurrentUser user, AppDbContext db, TaskService service, Action<DailyTask, DateOnly, DateTimeOffset> change, CancellationToken ct)
    {
        // Scoped to the caller: another user's task is indistinguishable from a missing one.
        var task = await db.DailyTasks.Include(t => t.Completion).Include(t => t.Verification)
            .SingleOrDefaultAsync(t => t.Id == id && t.UserId == user.UserId, ct);
        if (task is null)
        {
            return Results.NotFound();
        }

        var day = await service.GetUserDayAsync(user.UserId, ct);
        try
        {
            change(task, day.Today, service.UtcNow);
            await db.SaveChangesAsync(ct);
        }
        catch (TaskNotActionableException ex)
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: ex.Message);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "The task was changed at the same time. Please refresh.");
        }

        var templates = await service.TemplatesForAsync([task], ct);
        return Results.Ok(TaskService.ToDto(task, templates[task.TemplateId], RequestLanguage.Resolve(request, day.Language), day.Today));
    }

    internal static async Task<IResult> GetHistoryAsync(DateOnly from, DateOnly to, HttpRequest request, ICurrentUser user, TaskService service, CancellationToken ct)
    {
        if (to < from || to.DayNumber - from.DayNumber >= MaxRangeDays)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["range"] = [$"'to' must be on or after 'from' and the range at most {MaxRangeDays} days."],
            });
        }

        var day = await service.GetUserDayAsync(user.UserId, ct);
        var tasks = await service.LoadRangeAsync(user.UserId, from, to, ct);
        var templates = await service.TemplatesForAsync(tasks, ct);
        var language = RequestLanguage.Resolve(request, day.Language);
        return Results.Ok(tasks.Select(t => TaskService.ToDto(t, templates[t.TemplateId], language, day.Today)).ToList());
    }

    internal static async Task<IResult> GetCalendarAsync(int year, int month, ICurrentUser user, TaskService service, CancellationToken ct)
    {
        if (year is < 2000 or > 2100 || month is < 1 or > 12)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["month"] = ["Invalid year or month."] });
        }

        var first = new DateOnly(year, month, 1);
        var last = first.AddMonths(1).AddDays(-1);
        var day = await service.GetUserDayAsync(user.UserId, ct);
        var tasks = await service.LoadRangeAsync(user.UserId, first, last, ct);
        var byDate = tasks.ToLookup(t => t.LocalDate);

        var days = new List<TaskCalendarDayDto>();
        for (var d = first; d <= last && d <= day.Today; d = d.AddDays(1))
        {
            var statuses = byDate[d].Select(t => TaskService.DisplayStatus(t, day.Today)).ToList();
            days.Add(new TaskCalendarDayDto(
                d,
                statuses.Count,
                statuses.Count(s => s == TaskDisplayStatus.Completed),
                statuses.Count(s => s == TaskDisplayStatus.Skipped),
                statuses.Count(s => s == TaskDisplayStatus.NotDone)));
        }

        return Results.Ok(new TaskCalendarDto(year, month, days));
    }

    private static async Task<TodayTasksDto> ToTodayDtoAsync(TaskService service, TaskService.UserDay day, List<DailyTask> tasks, CancellationToken ct)
    {
        var templates = await service.TemplatesForAsync(tasks, ct);
        return new TodayTasksDto(
            day.Today,
            tasks.Any(t => t.GentleRestart),
            day.DailyTaskLimit,
            tasks.OrderBy(t => t.SortOrder).Select(t => TaskService.ToDto(t, templates[t.TemplateId], day.Language, day.Today)).ToList());
    }
}

internal sealed class CompleteTaskRequestValidator : AbstractValidator<CompleteTaskRequest>
{
    public CompleteTaskRequestValidator()
    {
        RuleFor(r => r.Note).MaximumLength(TaskCompletion.NoteMaxLength);
    }
}
