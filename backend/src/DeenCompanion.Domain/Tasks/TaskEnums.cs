namespace DeenCompanion.Domain.Tasks;

public enum TaskCategory
{
    Salah = 1,
    Quran = 2,
    Hadith = 3,
    Zikr = 4,
    Dua = 5,
    IslamicKnowledge = 6,
    Character = 7,
    Family = 8,
    Reflection = 9,
}

public enum TaskType
{
    Action = 1,
    Reading = 2,
    Reflection = 3,
    Counter = 4,
    Quiz = 5,
}

/// <summary>How a task is meant to be completed. Only self-reporting is available until later phases.</summary>
public enum CompletionMethod
{
    SelfReported = 1,
    InAppReading = 2,
    QuizBased = 3,
    CounterBased = 4,
}

public enum TaskDifficulty
{
    Easy = 1,
    Moderate = 2,
}

/// <summary>Suggested part of the day (a suggestion, not a deadline).</summary>
public enum ScheduledWindow
{
    Anytime = 0,
    Morning = 1,
    Afternoon = 2,
    Evening = 3,
}

/// <summary>
/// Generic templates contain no religious text, claims of reward, or rulings.
/// Religious templates direct a specific act of worship or carry religious
/// content and need a qualified reviewer (D-048).
/// </summary>
public enum TemplateContentKind
{
    Generic = 1,
    Religious = 2,
}

public enum TemplateReviewStatus
{
    Draft = 0,
    Reviewed = 1,
    Approved = 2,
    Retired = 3,
}

public enum DailyTaskStatus
{
    Pending = 0,
    InProgress = 1,
    Completed = 2,
    Skipped = 3,
}

/// <summary>
/// Verification is separate from completion (plan §2.4): a self-reported
/// completion is recorded honestly as not verifiable by the app.
/// </summary>
public enum VerificationStatus
{
    /// <summary>Completion was self-reported; the app cannot observe it.</summary>
    SelfReported = 1,

    /// <summary>Evidence recorded by the app (counter etc.) — later phases.</summary>
    Verified = 2,

    NotVerified = 3,

    /// <summary>
    /// A quiz on the assigned ayahs was answered; the score, the app's reading
    /// record and the user's self-report are stored separately. This does not
    /// prove attentive reading (plan Phase 7).
    /// </summary>
    QuizCompleted = 4,
}

/// <summary>Where a daily task came from.</summary>
public enum GenerationSource
{
    /// <summary>Deterministic selection from approved templates.</summary>
    TemplateEngine = 1,
}
