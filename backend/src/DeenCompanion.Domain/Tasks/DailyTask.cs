namespace DeenCompanion.Domain.Tasks;

/// <summary>
/// A task assigned to a user for one local date. Unfinished tasks are never
/// carried over: once their date has passed they simply count as "not done"
/// (no backlog, plan §2.5).
/// </summary>
public sealed class DailyTask
{
    private DailyTask()
    {
    }

    public DailyTask(Guid userId, DateOnly localDate, TaskTemplate template, int sortOrder, bool gentleRestart, DateTimeOffset nowUtc, string? assignedContentReference = null)
    {
        ArgumentNullException.ThrowIfNull(template);
        if (!template.IsAssignable)
        {
            throw new InvalidOperationException($"Template '{template.Key}' is not approved for assignment.");
        }

        Id = Guid.NewGuid();
        UserId = userId;
        LocalDate = localDate;
        TemplateId = template.Id;
        TemplateVersion = template.Version;
        Category = template.Category;
        DurationMinutes = template.DurationMinutes;
        CompletionMethod = template.CompletionMethod;
        if (Quran.QuranRange.TryParseNextPassageRule(template.ContentReference, out _)
            && !Quran.QuranRange.TryParse(assignedContentReference, out _))
        {
            throw new InvalidOperationException($"Template '{template.Key}' needs an exact assigned passage.");
        }

        ContentReference = assignedContentReference ?? template.ContentReference;
        SortOrder = sortOrder;
        GentleRestart = gentleRestart;
        Status = DailyTaskStatus.Pending;
        GenerationSource = GenerationSource.TemplateEngine;
        CreatedAtUtc = nowUtc;
        UpdatedAtUtc = nowUtc;
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public DateOnly LocalDate { get; private set; }

    public Guid TemplateId { get; private set; }

    /// <summary>Template version used when the task was assigned.</summary>
    public int TemplateVersion { get; private set; }

    public TaskCategory Category { get; private set; }

    public int DurationMinutes { get; private set; }

    public CompletionMethod CompletionMethod { get; private set; }

    /// <summary>
    /// The exact content assigned for this day, e.g. "quran:112:1-4" (resolved
    /// from the template's rule at generation), or the template's app pointer.
    /// </summary>
    public string? ContentReference { get; private set; }

    public int SortOrder { get; private set; }

    /// <summary>True when this day was generated as a lighter "gentle restart" day (D-049).</summary>
    public bool GentleRestart { get; private set; }

    public DailyTaskStatus Status { get; private set; }

    public GenerationSource GenerationSource { get; private set; }

    public DateTimeOffset? StartedAtUtc { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset UpdatedAtUtc { get; private set; }

    public byte[] RowVersion { get; private set; } = [];

    public TaskCompletion? Completion { get; private set; }

    public TaskVerification? Verification { get; private set; }

    public bool IsOpen => Status is DailyTaskStatus.Pending or DailyTaskStatus.InProgress;

    /// <summary>Tasks can only be acted on during their own local day.</summary>
    public bool IsActionableOn(DateOnly today) => LocalDate == today && IsOpen;

    public void Start(DateOnly today, DateTimeOffset nowUtc)
    {
        EnsureActionable(today);
        Status = DailyTaskStatus.InProgress;
        StartedAtUtc ??= nowUtc;
        UpdatedAtUtc = nowUtc;
    }

    /// <summary>
    /// Marks the task done. A self-reported completion gets a verification
    /// record stating exactly that — it is never presented as verified.
    /// </summary>
    public void Complete(DateOnly today, CompletionMethod method, string? note, DateTimeOffset nowUtc)
    {
        EnsureActionable(today);
        if (method != CompletionMethod.SelfReported)
        {
            throw new InvalidOperationException("Use the quiz to complete a task by quiz.");
        }

        Status = DailyTaskStatus.Completed;
        Completion = new TaskCompletion(Id, method, note, nowUtc);
        Verification = new TaskVerification(Id, VerificationStatus.SelfReported, method, nowUtc);
        UpdatedAtUtc = nowUtc;
    }

    /// <summary>
    /// Completes the task through a quiz on its assigned ayahs. The quiz score,
    /// the app's reading record and the user's self-report are recorded as
    /// separate facts; none of them is presented as proof of reading.
    /// </summary>
    public void CompleteWithQuiz(DateOnly today, QuizEvidence evidence, DateTimeOffset nowUtc)
    {
        ArgumentNullException.ThrowIfNull(evidence);
        EnsureActionable(today);
        Status = DailyTaskStatus.Completed;
        Completion = new TaskCompletion(Id, CompletionMethod.QuizBased, null, nowUtc);
        Verification = TaskVerification.ForQuiz(Id, evidence, nowUtc);
        UpdatedAtUtc = nowUtc;
    }

    public void Skip(DateOnly today, DateTimeOffset nowUtc)
    {
        EnsureActionable(today);
        Status = DailyTaskStatus.Skipped;
        UpdatedAtUtc = nowUtc;
    }

    private void EnsureActionable(DateOnly today)
    {
        if (LocalDate != today)
        {
            throw new TaskNotActionableException("Only today's tasks can be changed.");
        }

        if (!IsOpen)
        {
            throw new TaskNotActionableException("This task is already finished.");
        }
    }
}

public sealed class TaskCompletion
{
    public const int NoteMaxLength = 500;

    private TaskCompletion()
    {
    }

    public TaskCompletion(Guid dailyTaskId, CompletionMethod method, string? note, DateTimeOffset nowUtc)
    {
        if (note is { Length: > NoteMaxLength })
        {
            throw new ArgumentException("Note is too long.", nameof(note));
        }

        Id = Guid.NewGuid();
        DailyTaskId = dailyTaskId;
        Method = method;
        Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        CompletedAtUtc = nowUtc;
    }

    public Guid Id { get; private set; }

    public Guid DailyTaskId { get; private set; }

    public CompletionMethod Method { get; private set; }

    /// <summary>Optional private note from the user.</summary>
    public string? Note { get; private set; }

    public DateTimeOffset CompletedAtUtc { get; private set; }
}

public sealed class TaskVerification
{
    private TaskVerification()
    {
    }

    public TaskVerification(Guid dailyTaskId, VerificationStatus status, CompletionMethod method, DateTimeOffset nowUtc)
    {
        Id = Guid.NewGuid();
        DailyTaskId = dailyTaskId;
        Status = status;
        Method = method;
        RecordedAtUtc = nowUtc;
    }

    internal static TaskVerification ForQuiz(Guid dailyTaskId, QuizEvidence evidence, DateTimeOffset nowUtc)
    {
        if (evidence.Scored < 0 || evidence.Correct < 0 || evidence.Correct > evidence.Scored)
        {
            throw new ArgumentOutOfRangeException(nameof(evidence), "Invalid quiz score.");
        }

        return new TaskVerification(dailyTaskId, VerificationStatus.QuizCompleted, CompletionMethod.QuizBased, nowUtc)
        {
            QuizAttemptId = evidence.QuizAttemptId,
            QuizCorrect = evidence.Correct,
            QuizScored = evidence.Scored,
            ReadingRecorded = evidence.ReadingRecorded,
            SelfReportedReading = evidence.SelfReportedReading,
        };
    }

    public Guid Id { get; private set; }

    public Guid DailyTaskId { get; private set; }

    public VerificationStatus Status { get; private set; }

    /// <summary>The method that produced this verification result.</summary>
    public CompletionMethod Method { get; private set; }

    public DateTimeOffset RecordedAtUtc { get; private set; }

    /// <summary>Quiz evidence: the attempt and its score (choice questions only).</summary>
    public Guid? QuizAttemptId { get; private set; }

    public int? QuizCorrect { get; private set; }

    public int? QuizScored { get; private set; }

    /// <summary>Whether the app recorded the assigned ayahs on screen that day (activity, not proof).</summary>
    public bool? ReadingRecorded { get; private set; }

    /// <summary>The user's own statement that they read the ayahs.</summary>
    public bool? SelfReportedReading { get; private set; }
}

/// <summary>What a quiz-based completion records, each fact kept separate.</summary>
public sealed record QuizEvidence(Guid QuizAttemptId, int Correct, int Scored, bool ReadingRecorded, bool? SelfReportedReading);

public sealed class TaskNotActionableException(string message) : InvalidOperationException(message);
