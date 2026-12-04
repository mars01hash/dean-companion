namespace DeenCompanion.Domain.Tasks;

/// <summary>
/// A reviewed, versioned blueprint for a small daily task. Tasks are only ever
/// created from templates — never invented by an LLM (plan Phase 5).
/// Only <see cref="TemplateReviewStatus.Approved"/> templates are assignable.
/// </summary>
public sealed class TaskTemplate
{
    public const int KeyMaxLength = 80;
    public const int ContentReferenceMaxLength = 120;
    public const int ReviewerMaxLength = 120;
    public const int ReviewNoteMaxLength = 500;

    private readonly List<TaskTemplateTranslation> _translations = [];

    private TaskTemplate()
    {
    }

    public TaskTemplate(string key, DateTimeOffset nowUtc)
    {
        Id = Guid.NewGuid();
        Key = key;
        CreatedAtUtc = nowUtc;
        Version = 0;
    }

    public Guid Id { get; private set; }

    /// <summary>Stable identifier from the seed file, e.g. "reflection.gratitude".</summary>
    public string Key { get; private set; } = string.Empty;

    public TaskCategory Category { get; private set; }

    public TaskType TaskType { get; private set; }

    public CompletionMethod CompletionMethod { get; private set; }

    public int DurationMinutes { get; private set; }

    public TaskDifficulty Difficulty { get; private set; }

    public ScheduledWindow ScheduledWindow { get; private set; }

    /// <summary>Optional pointer to content or an app area, e.g. "app:prayer". Never content itself.</summary>
    public string? ContentReference { get; private set; }

    public TemplateContentKind ContentKind { get; private set; }

    public TemplateReviewStatus ReviewStatus { get; private set; }

    /// <summary>Who reviewed/approved it. Null for unreviewed drafts.</summary>
    public string? ReviewedBy { get; private set; }

    public string? ReviewNote { get; private set; }

    public int Version { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset UpdatedAtUtc { get; private set; }

    public IReadOnlyCollection<TaskTemplateTranslation> Translations => _translations;

    /// <summary>
    /// Assignable only when approved; religious templates additionally need a
    /// named reviewer (D-048).
    /// </summary>
    public bool IsAssignable =>
        ReviewStatus == TemplateReviewStatus.Approved
        && (ContentKind == TemplateContentKind.Generic || !string.IsNullOrWhiteSpace(ReviewedBy));

    /// <summary>Applies a new version from the seed source. Ignored if the version is not newer.</summary>
    public bool ApplyVersion(TaskTemplateDefinition definition, DateTimeOffset nowUtc)
    {
        ArgumentNullException.ThrowIfNull(definition);
        if (definition.Version <= Version)
        {
            return false;
        }

        if (definition.DurationMinutes is < 1 or > 60)
        {
            throw new ArgumentOutOfRangeException(nameof(definition), "Template duration must be 1–60 minutes.");
        }

        if (!definition.Translations.ContainsKey("en"))
        {
            throw new ArgumentException($"Template '{Key}' needs an English translation.", nameof(definition));
        }

        Category = definition.Category;
        TaskType = definition.TaskType;
        CompletionMethod = definition.CompletionMethod;
        DurationMinutes = definition.DurationMinutes;
        Difficulty = definition.Difficulty;
        ScheduledWindow = definition.ScheduledWindow;
        ContentReference = definition.ContentReference;
        ContentKind = definition.ContentKind;
        ReviewStatus = definition.ReviewStatus;
        ReviewedBy = definition.ReviewedBy;
        ReviewNote = definition.ReviewNote;
        Version = definition.Version;
        UpdatedAtUtc = nowUtc;

        foreach (var (language, text) in definition.Translations)
        {
            var existing = _translations.FirstOrDefault(t => t.Language == language);
            if (existing is null)
            {
                _translations.Add(new TaskTemplateTranslation(Id, language, text.Title, text.Instructions));
            }
            else
            {
                existing.Update(text.Title, text.Instructions);
            }
        }

        return true;
    }

    /// <summary>Title and instructions in <paramref name="language"/>, falling back to English.</summary>
    public TaskTemplateTranslation TextFor(string language) =>
        _translations.FirstOrDefault(t => t.Language == language)
        ?? _translations.First(t => t.Language == "en");
}

public sealed class TaskTemplateTranslation
{
    public const int TitleMaxLength = 120;
    public const int InstructionsMaxLength = 600;

    private TaskTemplateTranslation()
    {
    }

    public TaskTemplateTranslation(Guid templateId, string language, string title, string instructions)
    {
        TemplateId = templateId;
        Language = language;
        Update(title, instructions);
    }

    public Guid TemplateId { get; private set; }

    public string Language { get; private set; } = string.Empty;

    public string Title { get; private set; } = string.Empty;

    public string Instructions { get; private set; } = string.Empty;

    public void Update(string title, string instructions)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Length > TitleMaxLength)
        {
            throw new ArgumentException("Title is required (max 120).", nameof(title));
        }

        if (string.IsNullOrWhiteSpace(instructions) || instructions.Length > InstructionsMaxLength)
        {
            throw new ArgumentException("Instructions are required (max 600).", nameof(instructions));
        }

        Title = title.Trim();
        Instructions = instructions.Trim();
    }
}

/// <summary>A template as defined in the seed file (database/seed/task-templates.json).</summary>
public sealed record TaskTemplateDefinition(
    string Key,
    int Version,
    TaskCategory Category,
    TaskType TaskType,
    CompletionMethod CompletionMethod,
    int DurationMinutes,
    TaskDifficulty Difficulty,
    ScheduledWindow ScheduledWindow,
    string? ContentReference,
    TemplateContentKind ContentKind,
    TemplateReviewStatus ReviewStatus,
    string? ReviewedBy,
    string? ReviewNote,
    IReadOnlyDictionary<string, TaskText> Translations);

public sealed record TaskText(string Title, string Instructions);
