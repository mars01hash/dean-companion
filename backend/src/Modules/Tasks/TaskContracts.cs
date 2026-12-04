using DeenCompanion.Domain.Tasks;

namespace DeenCompanion.Modules.Tasks;

/// <summary>Status as shown to the user. <see cref="NotDone"/> = an open task whose day has passed (never carried over).</summary>
public enum TaskDisplayStatus
{
    Pending = 0,
    InProgress = 1,
    Completed = 2,
    Skipped = 3,
    NotDone = 4,
}

/// <param name="Title">In the user's language (English fallback).</param>
/// <param name="Instructions">In the user's language (English fallback).</param>
/// <param name="Language">Language of Title/Instructions.</param>
/// <param name="Status">Completion lifecycle.</param>
/// <param name="VerificationStatus">Separate from completion: null until completed; SelfReported for self-reported completion.</param>
/// <param name="ContentReference">Exact assigned content, e.g. "quran:112:1-4", or an app pointer.</param>
/// <param name="Verification">How completion was verified, with each piece of evidence kept separate.</param>
public sealed record DailyTaskDto(
    Guid Id,
    DateOnly LocalDate,
    string TemplateKey,
    int TemplateVersion,
    TaskCategory Category,
    TaskType TaskType,
    CompletionMethod CompletionMethod,
    int DurationMinutes,
    TaskDifficulty Difficulty,
    ScheduledWindow ScheduledWindow,
    string? ContentReference,
    string Title,
    string Instructions,
    string Language,
    TaskDisplayStatus Status,
    VerificationStatus? VerificationStatus,
    GenerationSource GenerationSource,
    DateTimeOffset? StartedAtUtc,
    DateTimeOffset? CompletedAtUtc,
    string? CompletionNote,
    TaskVerificationDto? Verification);

/// <summary>
/// What the app recorded when the task was completed. For a quiz-based
/// completion the quiz score, the app's reading record and the user's
/// self-report are separate fields — none of them proves attentive reading.
/// </summary>
public sealed record TaskVerificationDto(
    VerificationStatus Status,
    CompletionMethod Method,
    DateTimeOffset RecordedAtUtc,
    Guid? QuizAttemptId,
    int? QuizCorrect,
    int? QuizScored,
    bool? ReadingRecorded,
    bool? SelfReportedReading);

/// <param name="GentleRestart">True when today was made lighter after several quiet days.</param>
/// <param name="DailyTaskLimit">The user's limit when the day was generated (tasks may be fewer).</param>
public sealed record TodayTasksDto(DateOnly LocalDate, bool GentleRestart, int DailyTaskLimit, IReadOnlyList<DailyTaskDto> Tasks);

public sealed record CompleteTaskRequest(string? Note);

public sealed record TaskCalendarDayDto(DateOnly LocalDate, int Assigned, int Completed, int Skipped, int NotDone);

/// <summary>Factual monthly overview. Not a score.</summary>
public sealed record TaskCalendarDto(int Year, int Month, IReadOnlyList<TaskCalendarDayDto> Days);
