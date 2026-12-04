using DeenCompanion.Application.Common;
using DeenCompanion.Application.Common.Http;
using DeenCompanion.Domain.Content;
using DeenCompanion.Domain.Prayer;
using DeenCompanion.Domain.Quran;
using DeenCompanion.Domain.Tasks;
using DeenCompanion.Domain.Users;
using DeenCompanion.Infrastructure.Persistence;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DeenCompanion.Modules.Quran.Quiz;

/// <summary>Quran quiz: creation for an exact range or a task's assigned ayahs, submission, scoring and task verification.</summary>
public static class QuizEndpoints
{
    public const int MaxBankQuestionsPerQuiz = 2;
    public const int MaxHistory = 50;

    public const string Disclaimer =
        "This result shows how your choices matched the approved text and translation. It does not show how attentively you read.";

    public static RouteGroupBuilder MapQuizEndpoints(this RouteGroupBuilder v1)
    {
        ArgumentNullException.ThrowIfNull(v1);
        var quizzes = v1.MapGroup("/quran/quizzes").WithTags("Quran quiz").RequireAuthorization();

        quizzes.MapPost("/", CreateAsync)
            .WithName("CreateQuranQuiz")
            .WithSummary("Start a quiz for a task's assigned ayahs (idempotent per task) or for an exact range of 1–10 ayahs")
            .WithValidation<CreateQuizRequest>()
            .Produces<QuizDto>(StatusCodes.Status201Created)
            .Produces<QuizDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        quizzes.MapGet("/", ListAsync)
            .WithName("ListQuranQuizzes")
            .WithSummary("The user's recent quizzes (newest first)")
            .Produces<IReadOnlyList<QuizSummaryDto>>();

        quizzes.MapGet("/{id:guid}", GetAsync)
            .WithName("GetQuranQuiz")
            .WithSummary("A quiz; answers, correct options and the score appear only after submission")
            .Produces<QuizDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        quizzes.MapPost("/{id:guid}/submit", SubmitAsync)
            .WithName("SubmitQuranQuiz")
            .WithSummary("Submit answers once (an identical repeat returns the same result); completes a linked task with quiz evidence")
            .WithValidation<SubmitQuizRequest>()
            .Produces<QuizDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        quizzes.MapPut("/{id:guid}/answers/{questionId:guid}/self-assessment", SelfAssessAsync)
            .WithName("SelfAssessQuranQuizAnswer")
            .WithSummary("After submission: the user's own comparison of a short answer with the approved translation (not scored)")
            .WithValidation<SelfAssessmentRequest>()
            .Produces<QuizDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return v1;
    }

    internal static async Task<IResult> CreateAsync(CreateQuizRequest body, HttpRequest request, ICurrentUser user, AppDbContext db, IClock clock, CancellationToken ct)
    {
        var now = clock.UtcNow;
        var prefs = await db.UserPreferences.AsNoTracking().SingleAsync(p => p.UserId == user.UserId, ct);
        var today = UserCalendar.Today(prefs.TimeZoneId, now);

        QuranRange range;
        Guid? taskId = null;
        if (body.DailyTaskId is { } requestedTaskId)
        {
            var task = await db.DailyTasks.AsNoTracking().SingleOrDefaultAsync(t => t.Id == requestedTaskId && t.UserId == user.UserId, ct);
            if (task is null)
            {
                return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Task not found.");
            }

            var existing = await db.QuranQuizAttempts.AsNoTracking().Include(a => a.Answers).SingleOrDefaultAsync(a => a.DailyTaskId == task.Id, ct);
            if (existing is not null)
            {
                return Results.Ok(await ToDtoAsync(existing, db, ct));
            }

            if (!QuranRange.TryParse(task.ContentReference, out range))
            {
                return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "This task has no assigned ayahs.");
            }

            if (!task.IsActionableOn(today))
            {
                return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Only today's open tasks can be completed by quiz.");
            }

            taskId = task.Id;
        }
        else
        {
            range = new QuranRange(body.Surah!.Value, body.FromAyah!.Value, body.ToAyah!.Value);
        }

        var text = await db.ContentVersions.AsNoTracking().SingleOrDefaultAsync(v => v.ContentType == ContentType.QuranText && v.IsActive, ct);
        if (text is null)
        {
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "No approved Quran text is available.");
        }

        var surah = await db.QuranSurahs.AsNoTracking().SingleOrDefaultAsync(s => s.TextVersionId == text.Id && s.Number == range.Surah, ct);
        if (surah is null || range.To > surah.AyahCount)
        {
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "That surah or ayah does not exist.");
        }

        var language = body.Language ?? DefaultTranslationLanguage(RequestLanguage.Resolve(request, prefs.Language));
        var translation = await db.ContentVersions.AsNoTracking()
            .SingleOrDefaultAsync(v => v.ContentType == ContentType.QuranTranslation && v.IsActive && v.Language == language, ct);
        if (translation is null)
        {
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: $"No approved translation for language '{language}'.");
        }

        var arabic = await db.QuranAyahs.AsNoTracking()
            .Where(a => a.TextVersionId == text.Id && a.SurahNumber == range.Surah)
            .ToDictionaryAsync(a => a.AyahNumber, a => a.Text, ct);
        var translated = await db.QuranTranslations.AsNoTracking()
            .Where(t => t.TranslationVersionId == translation.Id && t.SurahNumber == range.Surah)
            .ToDictionaryAsync(t => t.AyahNumber, t => t.Text, ct);
        var source = arabic.OrderBy(a => a.Key)
            .Select(a => new SourceAyah(a.Key, a.Value, translated[a.Key]))
            .ToList();

        var attempt = new QuranQuizAttempt(user.UserId, taskId, range, language, text.Id, translation.Id, QuizGenerator.Version, today, now);
        var generated = QuizGenerator.Generate(range, source, QuizGenerator.SeedFrom(attempt.Id),
            new QuizGenerator.Context(text.Id, translation.Id, language, now));

        // Reviewed bank questions (e.g. main lesson) for exactly these ayahs, if a reviewer has approved any.
        var bank = await db.QuranQuizQuestions.Include(q => q.Options)
            .Where(q => q.Provenance == QuizQuestionProvenance.ReviewedBank && q.Status == QuizQuestionStatus.Approved && q.ReviewedBy != null
                        && q.Surah == range.Surah && q.AyahFrom >= range.From && q.AyahTo <= range.To && q.Language == language)
            .OrderBy(q => q.SourceKey)
            .Take(MaxBankQuestionsPerQuiz)
            .ToListAsync(ct);

        var ordered = generated.Take(generated.Count - 1).Concat(bank).Append(generated[^1]).ToList(); // reflection last
        attempt.SetQuestions(ordered);
        db.QuranQuizQuestions.AddRange(generated);
        db.QuranQuizAttempts.Add(attempt);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException) when (taskId is not null)
        {
            // A concurrent request created this task's quiz first: return that one.
            db.ChangeTracker.Clear();
            var winner = await db.QuranQuizAttempts.AsNoTracking().Include(a => a.Answers).SingleAsync(a => a.DailyTaskId == taskId, ct);
            return Results.Ok(await ToDtoAsync(winner, db, ct));
        }

        return Results.Created($"/api/v1/quran/quizzes/{attempt.Id}", await ToDtoAsync(attempt, db, ct));
    }

    internal static async Task<IResult> ListAsync(int? take, ICurrentUser user, AppDbContext db, CancellationToken ct)
    {
        var attempts = await db.QuranQuizAttempts.AsNoTracking()
            .Where(a => a.UserId == user.UserId)
            .OrderByDescending(a => a.CreatedAtUtc)
            .Take(Math.Clamp(take ?? 20, 1, MaxHistory))
            .ToListAsync(ct);
        return Results.Ok(attempts.Select(a => new QuizSummaryDto(
            a.Id, a.Range.ToString(), a.Surah, a.AyahFrom, a.AyahTo, a.Status, a.CorrectCount, a.ScoredCount, a.DailyTaskId,
            a.CreatedAtUtc, a.SubmittedAtUtc)).ToList());
    }

    internal static async Task<IResult> GetAsync(Guid id, ICurrentUser user, AppDbContext db, CancellationToken ct)
    {
        var attempt = await db.QuranQuizAttempts.AsNoTracking().Include(a => a.Answers).SingleOrDefaultAsync(a => a.Id == id && a.UserId == user.UserId, ct);
        return attempt is null ? Results.NotFound() : Results.Ok(await ToDtoAsync(attempt, db, ct));
    }

    internal static async Task<IResult> SubmitAsync(Guid id, SubmitQuizRequest body, ICurrentUser user, AppDbContext db, IClock clock, CancellationToken ct)
    {
        var answers = body.Answers.Select(a => new SubmittedAnswer(a.QuestionId, a.OptionId, a.Text)).ToList();
        var attempt = await db.QuranQuizAttempts.Include(a => a.Answers).SingleOrDefaultAsync(a => a.Id == id && a.UserId == user.UserId, ct);
        if (attempt is null)
        {
            return Results.NotFound();
        }

        if (attempt.Status == QuizAttemptStatus.Submitted)
        {
            return await RepeatedSubmissionAsync(attempt, answers, body.SelfReportedReading, db, ct);
        }

        var questionIds = attempt.Answers.Select(a => a.QuestionId).ToList();
        var questions = await db.QuranQuizQuestions.AsNoTracking().Include(q => q.Options)
            .Where(q => questionIds.Contains(q.Id))
            .ToDictionaryAsync(q => q.Id, ct);
        var now = clock.UtcNow;
        try
        {
            attempt.Submit(questions, answers, body.SelfReportedReading, now);
        }
        catch (InvalidQuizAnswerException ex)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["answers"] = [ex.Message] });
        }

        if (attempt.DailyTaskId is { } taskId)
        {
            await CompleteTaskAsync(attempt, taskId, user.UserId, db, now, ct);
        }

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Submitted concurrently: the first submission stands.
            db.ChangeTracker.Clear();
            var stored = await db.QuranQuizAttempts.AsNoTracking().Include(a => a.Answers).SingleAsync(a => a.Id == id, ct);
            return await RepeatedSubmissionAsync(stored, answers, body.SelfReportedReading, db, ct);
        }

        return Results.Ok(await ToDtoAsync(attempt, db, ct));
    }

    internal static async Task<IResult> SelfAssessAsync(Guid id, Guid questionId, SelfAssessmentRequest body, ICurrentUser user, AppDbContext db, CancellationToken ct)
    {
        var attempt = await db.QuranQuizAttempts.Include(a => a.Answers).SingleOrDefaultAsync(a => a.Id == id && a.UserId == user.UserId, ct);
        var answer = attempt?.Answers.SingleOrDefault(a => a.QuestionId == questionId);
        if (attempt is null || answer is null)
        {
            return Results.NotFound();
        }

        if (attempt.Status != QuizAttemptStatus.Submitted)
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Submit the quiz first, then compare your answer.");
        }

        var question = await db.QuranQuizQuestions.AsNoTracking().SingleAsync(q => q.Id == questionId, ct);
        try
        {
            answer.Assess(question, body.Assessment);
        }
        catch (InvalidQuizAnswerException ex)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["assessment"] = [ex.Message] });
        }

        await db.SaveChangesAsync(ct);
        return Results.Ok(await ToDtoAsync(attempt, db, ct));
    }

    /// <summary>English when the UI is Arabic (no Arabic translation of the Arabic text); otherwise the UI language.</summary>
    internal static string DefaultTranslationLanguage(string uiLanguage) =>
        uiLanguage == SupportedLanguages.Arabic ? SupportedLanguages.English : uiLanguage;

    /// <summary>
    /// Completes the linked task with quiz evidence. The score, the app's
    /// reading record for the assigned ayahs that day, and the user's
    /// self-report are recorded as three separate facts.
    /// </summary>
    private static async Task CompleteTaskAsync(QuranQuizAttempt attempt, Guid taskId, Guid userId, AppDbContext db, DateTimeOffset now, CancellationToken ct)
    {
        var task = await db.DailyTasks.Include(t => t.Completion).Include(t => t.Verification).SingleAsync(t => t.Id == taskId && t.UserId == userId, ct);
        var timeZone = await db.UserPreferences.AsNoTracking().Where(p => p.UserId == userId).Select(p => p.TimeZoneId).SingleAsync(ct);
        var today = UserCalendar.Today(timeZone, now);
        if (!task.IsActionableOn(today))
        {
            return; // e.g. already self-reported, or the day has passed: the quiz is still kept on its own
        }

        var r = attempt.Range;
        var readingRecorded = await db.QuranReadingSessions.AsNoTracking().AnyAsync(s =>
            s.UserId == userId && s.LocalDate == task.LocalDate
            && (s.StartSurah < r.Surah || (s.StartSurah == r.Surah && s.StartAyah <= r.To))
            && (s.EndSurah > r.Surah || (s.EndSurah == r.Surah && s.EndAyah >= r.From)), ct);
        task.CompleteWithQuiz(today, new QuizEvidence(attempt.Id, attempt.CorrectCount!.Value, attempt.ScoredCount!.Value, readingRecorded, attempt.SelfReportedReading), now);
    }

    private static async Task<IResult> RepeatedSubmissionAsync(QuranQuizAttempt attempt, IReadOnlyList<SubmittedAnswer> answers, bool? selfReported, AppDbContext db, CancellationToken ct) =>
        attempt.IsSameSubmission(answers, selfReported)
            ? Results.Ok(await ToDtoAsync(attempt, db, ct))
            : Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "This quiz has already been submitted with different answers.");

    internal static async Task<QuizDto> ToDtoAsync(QuranQuizAttempt attempt, AppDbContext db, CancellationToken ct)
    {
        var questionIds = attempt.Answers.Select(a => a.QuestionId).ToList();
        var questions = await db.QuranQuizQuestions.AsNoTracking().Include(q => q.Options)
            .Where(q => questionIds.Contains(q.Id))
            .ToDictionaryAsync(q => q.Id, ct);
        var ayahs = await db.QuranAyahs.AsNoTracking()
            .Where(a => a.TextVersionId == attempt.TextVersionId && a.SurahNumber == attempt.Surah && a.AyahNumber >= attempt.AyahFrom && a.AyahNumber <= attempt.AyahTo)
            .ToDictionaryAsync(a => a.AyahNumber, a => a.Text, ct);
        var versions = await db.ContentVersions.AsNoTracking()
            .Where(v => v.Id == attempt.TextVersionId || v.Id == attempt.TranslationVersionId)
            .ToDictionaryAsync(v => v.Id, ct);

        var submitted = attempt.Status == QuizAttemptStatus.Submitted;
        var translations = submitted
            ? await db.QuranTranslations.AsNoTracking()
                .Where(t => t.TranslationVersionId == attempt.TranslationVersionId && t.SurahNumber == attempt.Surah
                            && t.AyahNumber >= attempt.AyahFrom && t.AyahNumber <= attempt.AyahTo)
                .ToDictionaryAsync(t => t.AyahNumber, ct)
            : [];
        var attribution = versions[attempt.TranslationVersionId].Attribution;

        QuizExplanationDto Explain(QuranQuizQuestion q, QuranQuizAnswer answer)
        {
            // The ayahs that answer the question, shown with their approved translation and the translator's notes.
            IEnumerable<int> relevant = q.PromptKey switch
            {
                QuizGenerator.PromptMeaning or QuizGenerator.PromptOwnWords => [q.AyahFrom],
                _ => Enumerable.Range(q.AyahFrom, q.AyahTo - q.AyahFrom + 1),
            };
            var items = relevant.Where(n => ayahs.ContainsKey(n) && translations.ContainsKey(n))
                .Select(n => new ExplanationAyahDto($"{q.Surah}:{n}", ayahs[n], translations[n].Text, translations[n].Footnotes))
                .ToList();
            var chosen = q.Options.SingleOrDefault(o => o.Id == answer.SelectedOptionId);
            var chosenReference = chosen is { IsCorrect: false, SourceAyah: { } ay } ? $"{chosen.SourceSurah}:{ay}" : null;
            return q.Provenance == QuizQuestionProvenance.ReviewedBank
                ? new QuizExplanationDto("reviewed", items, chosenReference, q.Explanation, q.ReviewedBy, attribution)
                : new QuizExplanationDto("source", items, chosenReference, null, null, attribution);
        }

        var items = attempt.Answers.OrderBy(a => a.Position).Select(answer =>
        {
            var q = questions[answer.QuestionId];
            IEnumerable<int> shown = q.PromptKey switch
            {
                QuizGenerator.PromptReflection => [],
                QuizGenerator.PromptMeaning or QuizGenerator.PromptNextAyah or QuizGenerator.PromptOwnWords => [q.AyahFrom],
                _ => Enumerable.Range(q.AyahFrom, q.AyahTo - q.AyahFrom + 1),
            };
            var reference = q.AyahFrom == q.AyahTo ? $"{q.Surah}:{q.AyahFrom}" : $"{q.Surah}:{q.AyahFrom}-{q.AyahTo}";
            return new QuizQuestionDto(
                q.Id,
                answer.Position,
                q.Type,
                q.Provenance,
                reference,
                q.PromptKey,
                q.PromptText,
                shown.Where(ayahs.ContainsKey).Select(n => new QuizAyahDto(q.Surah, n, $"{q.Surah}:{n}", ayahs[n])).ToList(),
                q.Provenance == QuizQuestionProvenance.ReviewedBank ? "text" : q.PromptKey == QuizGenerator.PromptNextAyah ? "quran" : "translation",
                q.Language,
                q.IsScored,
                q.Options.OrderBy(o => o.Position).Select(o => new QuizOptionDto(
                    o.Id,
                    o.Text,
                    submitted && o.SourceAyah is { } ay ? $"{o.SourceSurah}:{ay}" : null,
                    submitted ? o.IsCorrect : null)).ToList(),
                submitted ? new QuizAnswerDto(answer.SelectedOptionId, answer.TextAnswer, answer.IsCorrect, answer.SelfAssessment) : null,
                submitted ? q.ReferenceAnswer : null,
                submitted ? Explain(q, answer) : null);
        }).ToList();

        QuizTaskLinkDto? link = null;
        if (attempt.DailyTaskId is { } taskId)
        {
            var verification = await db.DailyTasks.AsNoTracking().Where(t => t.Id == taskId).Select(t => t.Verification).SingleOrDefaultAsync(ct);
            var byThisQuiz = verification?.QuizAttemptId == attempt.Id;
            link = new QuizTaskLinkDto(taskId, byThisQuiz, byThisQuiz ? verification!.ReadingRecorded : null);
        }

        return new QuizDto(
            attempt.Id,
            attempt.Surah,
            attempt.AyahFrom,
            attempt.AyahTo,
            attempt.Range.ToString(),
            attempt.Language,
            attempt.Status,
            items,
            submitted ? new QuizScoreDto(attempt.CorrectCount!.Value, attempt.ScoredCount!.Value, items.Count(i => !i.Scored), attempt.ScoringVersionUsed) : null,
            attempt.SelfReportedReading,
            link,
            QuranEndpoints.ToDto(versions[attempt.TextVersionId]),
            QuranEndpoints.ToDto(versions[attempt.TranslationVersionId]),
            attempt.GeneratorVersion,
            Disclaimer,
            attempt.CreatedAtUtc,
            attempt.SubmittedAtUtc);
    }
}

internal sealed class CreateQuizRequestValidator : AbstractValidator<CreateQuizRequest>
{
    public CreateQuizRequestValidator()
    {
        RuleFor(r => r)
            .Must(r => r.DailyTaskId is not null || (r.Surah is not null && r.FromAyah is not null && r.ToAyah is not null))
            .WithName("Range")
            .WithMessage("Give a task, or a surah with a first and last ayah.");
        When(r => r.DailyTaskId is null && r.Surah is not null && r.FromAyah is not null && r.ToAyah is not null, () =>
        {
            RuleFor(r => r.Surah!.Value).InclusiveBetween(1, QuranReference.SurahCount).WithName("Surah");
            RuleFor(r => r.FromAyah!.Value).GreaterThanOrEqualTo(1).WithName("FromAyah");
            RuleFor(r => r)
                .Must(r => r.ToAyah >= r.FromAyah && r.ToAyah - r.FromAyah < QuranQuizAttempt.MaxAyahs)
                .WithName("Range")
                .WithMessage($"A quiz covers 1–{QuranQuizAttempt.MaxAyahs} ayahs of one surah.");
        });
        RuleFor(r => r.Language).Must(l => l is null || SupportedLanguages.IsSupported(l)).WithMessage("Unsupported language.");
    }
}

internal sealed class SubmitQuizRequestValidator : AbstractValidator<SubmitQuizRequest>
{
    public SubmitQuizRequestValidator()
    {
        RuleFor(r => r.Answers).NotNull().Must(a => a.Count <= 20).WithMessage("Too many answers.");
        RuleForEach(r => r.Answers).ChildRules(a =>
        {
            a.RuleFor(x => x.QuestionId).NotEmpty();
            a.RuleFor(x => x.Text).MaximumLength(QuranQuizAnswer.TextMaxLength);
        });
    }
}

internal sealed class SelfAssessmentRequestValidator : AbstractValidator<SelfAssessmentRequest>
{
    public SelfAssessmentRequestValidator()
    {
        RuleFor(r => r.Assessment).IsInEnum();
    }
}
