namespace DeenCompanion.Domain.Quran;

/// <summary>Question types for the MVP (plan Phase 7).</summary>
public enum QuizQuestionType
{
    /// <summary>Choose one option, e.g. which ayah comes next (Arabic text).</summary>
    MultipleChoice = 1,

    /// <summary>Written answer; never auto-scored. Compared by the user with the approved translation.</summary>
    ShortAnswer = 2,

    /// <summary>Choose the approved translation of an ayah.</summary>
    MeaningComprehension = 3,

    /// <summary>Choose the main lesson. Interpretation: only from the reviewed bank.</summary>
    MainLesson = 4,

    /// <summary>Private written reflection; never scored.</summary>
    PracticalReflection = 5,
}

public enum QuizQuestionProvenance
{
    /// <summary>Written and approved by a named qualified reviewer (seed bank).</summary>
    ReviewedBank = 1,

    /// <summary>Built mechanically from verbatim approved text and translation only; no new claims (D-061).</summary>
    SourceDerived = 2,
}

public enum QuizQuestionStatus
{
    Draft = 0,

    /// <summary>Reviewed bank question approved by a named reviewer.</summary>
    Approved = 2,

    Retired = 3,

    /// <summary>Source-derived question that passed automatic validation against the source.</summary>
    AutoValidated = 4,
}

public enum QuizAttemptStatus
{
    Open = 0,
    Submitted = 1,
}

/// <summary>The user's own comparison of a short answer with the approved translation.</summary>
public enum SelfAssessment
{
    Matches = 1,
    Partly = 2,
    NotYet = 3,
}

/// <summary>
/// One quiz question tied to an exact ayah range of a specific content
/// version. Option text is copied verbatim from the source so the question
/// (and its score) stays reproducible.
/// </summary>
public sealed class QuranQuizQuestion
{
    public const int KeyMaxLength = 80;
    public const int PromptKeyMaxLength = 60;
    public const int PromptTextMaxLength = 600;
    public const int ReviewerMaxLength = 120;
    public const int ExplanationMaxLength = 2000;
    public const int MinOptions = 3;
    public const int MaxOptions = 5;

    private readonly List<QuranQuizOption> _options = [];

    private QuranQuizQuestion()
    {
    }

    private QuranQuizQuestion(
        QuizQuestionProvenance provenance, QuizQuestionType type, QuizQuestionStatus status, QuranRange subject,
        Guid textVersionId, Guid? translationVersionId, string language, string? promptKey, string? promptText,
        string? referenceAnswer, string? sourceKey, int sourceVersion, string? reviewedBy, DateTimeOffset nowUtc)
    {
        Id = Guid.NewGuid();
        Provenance = provenance;
        Type = type;
        Status = status;
        Surah = subject.Surah;
        AyahFrom = subject.From;
        AyahTo = subject.To;
        TextVersionId = textVersionId;
        TranslationVersionId = translationVersionId;
        Language = language;
        PromptKey = promptKey;
        PromptText = promptText;
        ReferenceAnswer = referenceAnswer;
        SourceKey = sourceKey;
        SourceVersion = sourceVersion;
        ReviewedBy = reviewedBy;
        CreatedAtUtc = nowUtc;
    }

    public Guid Id { get; private set; }

    public QuizQuestionProvenance Provenance { get; private set; }

    public QuizQuestionType Type { get; private set; }

    public QuizQuestionStatus Status { get; private set; }

    /// <summary>The exact verses the question is about.</summary>
    public int Surah { get; private set; }

    public int AyahFrom { get; private set; }

    public int AyahTo { get; private set; }

    public Guid TextVersionId { get; private set; }

    /// <summary>Translation version the option/reference text was copied from, if any.</summary>
    public Guid? TranslationVersionId { get; private set; }

    /// <summary>Language of the option and reference text.</summary>
    public string Language { get; private set; } = string.Empty;

    /// <summary>Source-derived: a fixed UI prompt (localised by the app), e.g. "meaning-of-ayah".</summary>
    public string? PromptKey { get; private set; }

    /// <summary>Reviewed bank: the reviewed prompt text in <see cref="Language"/>.</summary>
    public string? PromptText { get; private set; }

    /// <summary>Short answers: the approved translation shown after submission (verbatim).</summary>
    public string? ReferenceAnswer { get; private set; }

    /// <summary>
    /// Reviewed bank: the reviewer's explanation, shown after submission with
    /// the reviewer's name. Source-derived questions have none — their
    /// explanation is the approved translation and its translator's notes.
    /// </summary>
    public string? Explanation { get; private set; }

    /// <summary>Provenance key: the bank question key or the generator key.</summary>
    public string? SourceKey { get; private set; }

    /// <summary>Bank question version or generator version.</summary>
    public int SourceVersion { get; private set; }

    public string? ReviewedBy { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public IReadOnlyList<QuranQuizOption> Options => _options;

    public QuranRange Subject => new(Surah, AyahFrom, AyahTo);

    /// <summary>Only choice questions are scored; written answers never are.</summary>
    public bool IsScored => Type is QuizQuestionType.MultipleChoice or QuizQuestionType.MeaningComprehension or QuizQuestionType.MainLesson;

    /// <summary>Only approved bank questions and validated source-derived questions are served.</summary>
    public bool IsServable => Status switch
    {
        QuizQuestionStatus.Approved => Provenance == QuizQuestionProvenance.ReviewedBank && !string.IsNullOrWhiteSpace(ReviewedBy),
        QuizQuestionStatus.AutoValidated => Provenance == QuizQuestionProvenance.SourceDerived,
        _ => false,
    };

    public Guid? CorrectOptionId => _options.SingleOrDefault(o => o.IsCorrect)?.Id;

    /// <summary>Retires a bank question (a newer reviewed version replaces it). Retired questions are kept for past attempts.</summary>
    public void Retire() => Status = QuizQuestionStatus.Retired;

    /// <summary>A question built from verbatim source text by a generator; validated on creation.</summary>
    public static QuranQuizQuestion SourceDerived(
        QuizQuestionType type, QuranRange subject, Guid textVersionId, Guid? translationVersionId, string language, string promptKey,
        string? referenceAnswer, IEnumerable<QuizOptionDefinition> options, string generatorKey, int generatorVersion, DateTimeOffset nowUtc)
    {
        if (type == QuizQuestionType.MainLesson)
        {
            throw new InvalidQuizQuestionException("Main-lesson questions need interpretation and come only from the reviewed bank.");
        }

        var question = new QuranQuizQuestion(
            QuizQuestionProvenance.SourceDerived, type, QuizQuestionStatus.AutoValidated, subject, textVersionId, translationVersionId,
            language, promptKey, null, referenceAnswer, generatorKey, generatorVersion, null, nowUtc);
        question.AddOptions(options);
        question.Validate();
        return question;
    }

    /// <summary>A question from the reviewed bank (seed file). Drafts may be stored but are never served.</summary>
    public static QuranQuizQuestion FromBank(
        string key, int version, QuizQuestionType type, QuizQuestionStatus status, string? reviewedBy, QuranRange subject,
        Guid textVersionId, Guid? translationVersionId, string language, string promptText, string? referenceAnswer,
        IEnumerable<QuizOptionDefinition> options, DateTimeOffset nowUtc, string? explanation = null)
    {
        if (status == QuizQuestionStatus.AutoValidated)
        {
            throw new InvalidQuizQuestionException("Bank questions are Draft, Approved or Retired.");
        }

        var question = new QuranQuizQuestion(
            QuizQuestionProvenance.ReviewedBank, type, status, subject, textVersionId, translationVersionId, language, null, promptText,
            referenceAnswer, key, version, string.IsNullOrWhiteSpace(reviewedBy) ? null : reviewedBy.Trim(), nowUtc);
        question.Explanation = string.IsNullOrWhiteSpace(explanation) ? null : explanation.Trim();
        question.AddOptions(options);
        question.Validate();
        return question;
    }

    /// <summary>Structural rules every question must satisfy, whatever its origin.</summary>
    public void Validate()
    {
        if (!Subject.IsWellFormed)
        {
            throw new InvalidQuizQuestionException("The question must refer to a valid ayah range.");
        }

        if (string.IsNullOrWhiteSpace(Language))
        {
            throw new InvalidQuizQuestionException("The question language is required.");
        }

        if (Provenance == QuizQuestionProvenance.ReviewedBank)
        {
            if (string.IsNullOrWhiteSpace(PromptText) || PromptText.Length > PromptTextMaxLength)
            {
                throw new InvalidQuizQuestionException("A bank question needs prompt text (max 600).");
            }

            if (Status == QuizQuestionStatus.Approved && string.IsNullOrWhiteSpace(ReviewedBy))
            {
                throw new InvalidQuizQuestionException("A bank question cannot be approved without a named reviewer.");
            }

            if (Status == QuizQuestionStatus.Approved && IsScored && string.IsNullOrWhiteSpace(Explanation))
            {
                throw new InvalidQuizQuestionException("An approved choice question needs a reviewed explanation.");
            }

            if (Explanation is { Length: > ExplanationMaxLength })
            {
                throw new InvalidQuizQuestionException("The explanation is too long (max 2000).");
            }
        }
        else if (string.IsNullOrWhiteSpace(PromptKey))
        {
            throw new InvalidQuizQuestionException("A source-derived question needs a prompt key.");
        }

        if (IsScored)
        {
            if (_options.Count is < MinOptions or > MaxOptions)
            {
                throw new InvalidQuizQuestionException($"A choice question needs {MinOptions}–{MaxOptions} options.");
            }

            if (_options.Count(o => o.IsCorrect) != 1)
            {
                throw new InvalidQuizQuestionException("A choice question needs exactly one correct option.");
            }

            if (_options.Any(o => string.IsNullOrWhiteSpace(o.Text)))
            {
                throw new InvalidQuizQuestionException("Options cannot be empty.");
            }

            if (_options.Select(o => o.Text).Distinct(StringComparer.Ordinal).Count() != _options.Count)
            {
                throw new InvalidQuizQuestionException("Options must be different from each other.");
            }
        }
        else
        {
            if (_options.Count != 0)
            {
                throw new InvalidQuizQuestionException("Written questions have no options.");
            }

            if (Type == QuizQuestionType.ShortAnswer && string.IsNullOrWhiteSpace(ReferenceAnswer))
            {
                throw new InvalidQuizQuestionException("A short-answer question needs the approved reference text to compare with.");
            }
        }
    }

    private void AddOptions(IEnumerable<QuizOptionDefinition> options)
    {
        var position = 0;
        foreach (var option in options)
        {
            _options.Add(new QuranQuizOption(Id, position++, option));
        }
    }
}

/// <summary>An option as built by a generator or written in the bank.</summary>
/// <param name="SourceSurah">Where the verbatim text came from (null for reviewed free text).</param>
public sealed record QuizOptionDefinition(string Text, bool IsCorrect, int? SourceSurah = null, int? SourceAyah = null);

public sealed class QuranQuizOption
{
    private QuranQuizOption()
    {
    }

    internal QuranQuizOption(Guid questionId, int position, QuizOptionDefinition definition)
    {
        Id = Guid.NewGuid();
        QuestionId = questionId;
        Position = position;
        Text = definition.Text;
        IsCorrect = definition.IsCorrect;
        SourceSurah = definition.SourceSurah;
        SourceAyah = definition.SourceAyah;
    }

    public Guid Id { get; private set; }

    public Guid QuestionId { get; private set; }

    public int Position { get; private set; }

    /// <summary>Verbatim source text (translation or Arabic ayah) or reviewed bank text.</summary>
    public string Text { get; private set; } = string.Empty;

    public bool IsCorrect { get; private set; }

    public int? SourceSurah { get; private set; }

    public int? SourceAyah { get; private set; }
}

/// <summary>
/// One sitting of a quiz on an exact range. The quiz result is stored on its
/// own: it is not evidence of attentive reading (plan §2.4) and is kept apart
/// from reading activity and self-report.
/// </summary>
public sealed class QuranQuizAttempt
{
    public const int MaxAyahs = 10;
    public const int ScoringVersion = 1;

    private readonly List<QuranQuizAnswer> _answers = [];

    private QuranQuizAttempt()
    {
    }

    public QuranQuizAttempt(
        Guid userId, Guid? dailyTaskId, QuranRange range, string language, Guid textVersionId, Guid translationVersionId,
        int generatorVersion, DateOnly localDate, DateTimeOffset nowUtc)
    {
        if (!range.IsWellFormed || range.Length > MaxAyahs)
        {
            throw new InvalidQuizQuestionException($"A quiz covers 1–{MaxAyahs} ayahs of one surah.");
        }

        Id = Guid.NewGuid();
        UserId = userId;
        DailyTaskId = dailyTaskId;
        Surah = range.Surah;
        AyahFrom = range.From;
        AyahTo = range.To;
        Language = language;
        TextVersionId = textVersionId;
        TranslationVersionId = translationVersionId;
        GeneratorVersion = generatorVersion;
        LocalDate = localDate;
        Status = QuizAttemptStatus.Open;
        CreatedAtUtc = nowUtc;
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    /// <summary>The task this quiz verifies, if it was started from a task.</summary>
    public Guid? DailyTaskId { get; private set; }

    public int Surah { get; private set; }

    public int AyahFrom { get; private set; }

    public int AyahTo { get; private set; }

    public string Language { get; private set; } = string.Empty;

    public Guid TextVersionId { get; private set; }

    public Guid TranslationVersionId { get; private set; }

    public int GeneratorVersion { get; private set; }

    public int ScoringVersionUsed { get; private set; }

    public DateOnly LocalDate { get; private set; }

    public QuizAttemptStatus Status { get; private set; }

    /// <summary>Correct choice answers (null until submitted).</summary>
    public int? CorrectCount { get; private set; }

    /// <summary>Number of scored (choice) questions (null until submitted).</summary>
    public int? ScoredCount { get; private set; }

    /// <summary>The user's own statement "I read the ayahs" — a self-report, kept apart from the score.</summary>
    public bool? SelfReportedReading { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset? SubmittedAtUtc { get; private set; }

    public byte[] RowVersion { get; private set; } = [];

    public IReadOnlyList<QuranQuizAnswer> Answers => _answers;

    public QuranRange Range => new(Surah, AyahFrom, AyahTo);

    /// <summary>Attaches the questions (in order) when the quiz is created.</summary>
    public void SetQuestions(IReadOnlyList<QuranQuizQuestion> questions)
    {
        ArgumentNullException.ThrowIfNull(questions);
        if (_answers.Count > 0)
        {
            throw new InvalidOperationException("Questions are already set.");
        }

        if (questions.Count == 0)
        {
            throw new InvalidQuizQuestionException("A quiz needs at least one question.");
        }

        foreach (var question in questions)
        {
            if (!question.IsServable)
            {
                throw new InvalidQuizQuestionException("Only approved or validated questions can be used.");
            }

            if (question.Surah != Surah || question.AyahFrom < AyahFrom || question.AyahTo > AyahTo)
            {
                throw new InvalidQuizQuestionException("Every question must be about the quiz's own ayahs.");
            }
        }

        for (var i = 0; i < questions.Count; i++)
        {
            _answers.Add(new QuranQuizAnswer(Id, questions[i].Id, i));
        }
    }

    /// <summary>
    /// Records the answers and the score. A quiz is submitted once; the caller
    /// treats an identical repeat as the same submission.
    /// </summary>
    public void Submit(IReadOnlyDictionary<Guid, QuranQuizQuestion> questions, IReadOnlyList<SubmittedAnswer> answers, bool? selfReportedReading, DateTimeOffset nowUtc)
    {
        ArgumentNullException.ThrowIfNull(questions);
        ArgumentNullException.ThrowIfNull(answers);
        if (Status == QuizAttemptStatus.Submitted)
        {
            throw new QuizAlreadySubmittedException();
        }

        var byQuestion = new Dictionary<Guid, SubmittedAnswer>();
        foreach (var answer in answers)
        {
            if (_answers.All(a => a.QuestionId != answer.QuestionId) || !byQuestion.TryAdd(answer.QuestionId, answer))
            {
                throw new InvalidQuizAnswerException("Each answer must belong to a different question of this quiz.");
            }
        }

        foreach (var slot in _answers)
        {
            var question = questions[slot.QuestionId];
            byQuestion.TryGetValue(slot.QuestionId, out var given);
            slot.Record(question, given, nowUtc);
        }

        var score = QuizScoring.Score(_answers, questions);
        CorrectCount = score.Correct;
        ScoredCount = score.Scored;
        ScoringVersionUsed = ScoringVersion;
        SelfReportedReading = selfReportedReading;
        Status = QuizAttemptStatus.Submitted;
        SubmittedAtUtc = nowUtc;
    }

    /// <summary>True when <paramref name="answers"/> is exactly what was submitted (duplicate submission).</summary>
    public bool IsSameSubmission(IReadOnlyList<SubmittedAnswer> answers, bool? selfReportedReading)
    {
        ArgumentNullException.ThrowIfNull(answers);
        if (Status != QuizAttemptStatus.Submitted || selfReportedReading != SelfReportedReading)
        {
            return false;
        }

        var given = answers.ToDictionary(a => a.QuestionId);
        return answers.Count == given.Count
               && given.Keys.All(id => _answers.Any(a => a.QuestionId == id))
               && _answers.All(a =>
               {
                   given.TryGetValue(a.QuestionId, out var g);
                   return a.SelectedOptionId == g?.OptionId && a.TextAnswer == QuranQuizAnswer.CleanText(g?.Text);
               });
    }
}

/// <param name="Text">Short answer or reflection text (private).</param>
public sealed record SubmittedAnswer(Guid QuestionId, Guid? OptionId, string? Text);

public sealed class QuranQuizAnswer
{
    public const int TextMaxLength = 1000;

    private QuranQuizAnswer()
    {
    }

    internal QuranQuizAnswer(Guid attemptId, Guid questionId, int position)
    {
        AttemptId = attemptId;
        QuestionId = questionId;
        Position = position;
    }

    public Guid AttemptId { get; private set; }

    public Guid QuestionId { get; private set; }

    public int Position { get; private set; }

    public Guid? SelectedOptionId { get; private set; }

    /// <summary>The user's own words (short answer / reflection). Private.</summary>
    public string? TextAnswer { get; private set; }

    /// <summary>Choice questions: whether the choice matched the source. Null for written answers (never auto-scored).</summary>
    public bool? IsCorrect { get; private set; }

    /// <summary>Short answers: the user's own comparison with the approved translation.</summary>
    public SelfAssessment? SelfAssessment { get; private set; }

    public DateTimeOffset? AnsweredAtUtc { get; private set; }

    internal static string? CleanText(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    internal void Record(QuranQuizQuestion question, SubmittedAnswer? given, DateTimeOffset nowUtc)
    {
        if (question.IsScored)
        {
            if (given?.Text is not null)
            {
                throw new InvalidQuizAnswerException("Choice questions take an option, not text.");
            }

            if (given?.OptionId is { } optionId && question.Options.All(o => o.Id != optionId))
            {
                throw new InvalidQuizAnswerException("That option does not belong to the question.");
            }

            SelectedOptionId = given?.OptionId;
            IsCorrect = SelectedOptionId is not null && SelectedOptionId == question.CorrectOptionId;
        }
        else
        {
            if (given?.OptionId is not null)
            {
                throw new InvalidQuizAnswerException("Written questions take text, not an option.");
            }

            var text = CleanText(given?.Text);
            if (text is { Length: > TextMaxLength })
            {
                throw new InvalidQuizAnswerException("The answer is too long (max 1000 characters).");
            }

            TextAnswer = text;
            IsCorrect = null;
        }

        AnsweredAtUtc = given is null ? null : nowUtc;
    }

    public void Assess(QuranQuizQuestion question, SelfAssessment assessment)
    {
        ArgumentNullException.ThrowIfNull(question);
        if (question.Type != QuizQuestionType.ShortAnswer)
        {
            throw new InvalidQuizAnswerException("Only short answers are self-assessed.");
        }

        SelfAssessment = assessment;
    }
}

/// <summary>
/// Pure, versioned scoring: one point per correct choice answer; written
/// answers are never scored. Recomputing from stored answers always gives the
/// stored score (reproducible).
/// </summary>
public static class QuizScoring
{
    public static (int Correct, int Scored) Score(IEnumerable<QuranQuizAnswer> answers, IReadOnlyDictionary<Guid, QuranQuizQuestion> questions)
    {
        ArgumentNullException.ThrowIfNull(answers);
        ArgumentNullException.ThrowIfNull(questions);
        var correct = 0;
        var scored = 0;
        foreach (var answer in answers)
        {
            var question = questions[answer.QuestionId];
            if (!question.IsScored)
            {
                continue;
            }

            scored++;
            if (answer.SelectedOptionId is not null && answer.SelectedOptionId == question.CorrectOptionId)
            {
                correct++;
            }
        }

        return (correct, scored);
    }
}

public sealed class InvalidQuizQuestionException(string message) : InvalidOperationException(message);

public sealed class InvalidQuizAnswerException(string message) : InvalidOperationException(message);

public sealed class QuizAlreadySubmittedException() : InvalidOperationException("This quiz has already been submitted.");
