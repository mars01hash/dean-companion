using System.Net;
using System.Net.Http.Json;
using DeenCompanion.Domain.Content;
using DeenCompanion.Domain.Prayer;
using DeenCompanion.Domain.Quran;
using DeenCompanion.Domain.Tasks;
using DeenCompanion.IntegrationTests.Infrastructure;
using DeenCompanion.Modules.Quran.Import;
using DeenCompanion.Modules.Quran.Quiz;
using DeenCompanion.Modules.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DeenCompanion.IntegrationTests;

/// <summary>
/// Quiz against the real approved content. Correct answers are looked up in
/// the database (the API never reveals them before submission). Bank
/// fixtures use placeholder text only.
/// </summary>
[Collection(ApiTestGroup.Name)]
public sealed class QuranQuizTests(ApiFactory factory)
{
    private const string Quizzes = "/api/v1/quran/quizzes";
    private readonly ApiClient _api = new(factory.CreateClient());

    private async Task<(string Token, Guid UserId)> UserAsync(string language = "en")
    {
        var (_, auth) = await _api.RegisterAsync(language: language);
        return (auth.AccessToken, auth.UserId);
    }

    private async Task<(HttpStatusCode Status, QuizDto? Quiz)> SendAsync(HttpMethod method, string path, string token, object? body = null)
    {
        using var response = await _api.SendAsync(method, path, token, body);
        var quiz = response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<QuizDto>(ApiClient.Json) : null;
        return (response.StatusCode, quiz);
    }

    private async Task<QuizDto> CreateAsync(string token, object body, HttpStatusCode expected = HttpStatusCode.Created)
    {
        var (status, quiz) = await SendAsync(HttpMethod.Post, Quizzes, token, body);
        Assert.Equal(expected, status);
        return quiz!;
    }

    private Task<Dictionary<Guid, Guid>> CorrectOptionsAsync(QuizDto quiz) => factory.WithDbAsync(async db =>
    {
        var ids = quiz.Questions.Select(q => q.Id).ToList();
        return await db.Set<QuranQuizOption>().Where(o => ids.Contains(o.QuestionId) && o.IsCorrect).ToDictionaryAsync(o => o.QuestionId, o => o.Id);
    });

    /// <summary>Answers the first <paramref name="correctChoices"/> choice questions correctly and the rest wrongly.</summary>
    private async Task<object> AnswersAsync(QuizDto quiz, int correctChoices, bool? selfReported = null)
    {
        var correct = await CorrectOptionsAsync(quiz);
        var given = 0;
        var answers = quiz.Questions.Select(q => q.Scored
            ? new { questionId = q.Id, optionId = (Guid?)(given++ < correctChoices ? correct[q.Id] : q.Options.First(o => o.Id != correct[q.Id]).Id), text = (string?)null }
            : new { questionId = q.Id, optionId = (Guid?)null, text = (string?)"My own words." }).ToList();
        return new { answers, selfReportedReading = selfReported };
    }

    private async Task<DateOnly> TodayAsync(Guid userId) =>
        UserCalendar.Today(await factory.WithDbAsync(db => db.UserPreferences.Where(p => p.UserId == userId).Select(p => p.TimeZoneId).SingleAsync()), DateTimeOffset.UtcNow);

    /// <summary>
    /// Gives the user today's passage-quiz task. The religious template is
    /// approved only in memory to build the task and stored retired, so no
    /// other test's generation can ever pick it.
    /// </summary>
    private async Task<Guid> SeedQuizTaskAsync(Guid userId, string reference)
    {
        var today = await TodayAsync(userId);
        return await factory.WithDbAsync(async db =>
        {
            var key = $"test.quran-quiz-{Guid.NewGuid():N}";
            var now = DateTimeOffset.UtcNow;
            var template = new TaskTemplate(key, now);
            TaskTemplateDefinition Definition(int version, TemplateReviewStatus status) => new(
                key, version, TaskCategory.Quran, TaskType.Quiz, CompletionMethod.QuizBased, 10, TaskDifficulty.Easy, ScheduledWindow.Anytime,
                "quran:next-passage:5", TemplateContentKind.Religious, status, "Integration test reviewer", "TEST FIXTURE",
                new Dictionary<string, TaskText> { ["en"] = new("TEST FIXTURE title", "TEST FIXTURE instructions") });
            template.ApplyVersion(Definition(1, TemplateReviewStatus.Approved), now);
            var task = new DailyTask(userId, today, template, 0, false, now, reference);
            template.ApplyVersion(Definition(2, TemplateReviewStatus.Retired), now);
            db.TaskTemplates.Add(template);
            db.DailyTasks.Add(task);
            await db.SaveChangesAsync();
            return task.Id;
        });
    }

    [Fact]
    public async Task Quiz_is_linked_to_the_exact_verses_and_hides_answers_until_submitted()
    {
        var (token, _) = await UserAsync();

        var quiz = await CreateAsync(token, new { surah = 112, fromAyah = 1, toAyah = 4 });

        Assert.Equal(("112:1-4", 112, 1, 4), (quiz.Reference, quiz.Surah, quiz.FromAyah, quiz.ToAyah));
        Assert.Equal(QuizAttemptStatus.Open, quiz.Status);
        Assert.Equal("tanzil.quran-uthmani", quiz.Text.SourceKey);
        Assert.Equal("quranenc.english_saheeh", quiz.Translation.SourceKey);
        Assert.Contains("does not show how attentively you read", quiz.Disclaimer, StringComparison.Ordinal);
        Assert.Null(quiz.Score);
        Assert.Contains(quiz.Questions, q => q.Type == QuizQuestionType.MeaningComprehension);
        Assert.Contains(quiz.Questions, q => q.Type == QuizQuestionType.MultipleChoice);
        Assert.Contains(quiz.Questions, q => q.Type == QuizQuestionType.ShortAnswer);
        Assert.Equal(QuizQuestionType.PracticalReflection, quiz.Questions[^1].Type);
        Assert.All(quiz.Questions, q =>
        {
            Assert.Null(q.Answer);
            Assert.Null(q.ReferenceAnswer);
            Assert.All(q.Options, o => Assert.True(o.IsCorrect is null && o.Reference is null));
        });

        var (ayahs, translations) = await factory.WithDbAsync(async db =>
        {
            var text = await db.ContentVersions.SingleAsync(v => v.ContentType == ContentType.QuranText && v.IsActive);
            var en = await db.ContentVersions.SingleAsync(v => v.ContentType == ContentType.QuranTranslation && v.IsActive && v.Language == "en");
            return (await db.QuranAyahs.Where(a => a.TextVersionId == text.Id && a.SurahNumber == 112).ToDictionaryAsync(a => a.AyahNumber, a => a.Text),
                await db.QuranTranslations.Where(t => t.TranslationVersionId == en.Id && t.SurahNumber == 112).ToDictionaryAsync(t => t.AyahNumber, t => t.Text));
        });
        foreach (var q in quiz.Questions)
        {
            Assert.All(q.ShownAyahs, a => Assert.Equal(ayahs[a.Ayah], a.Text)); // verbatim Arabic
            var pool = q.OptionKind == "quran" ? ayahs.Values : translations.Values;
            Assert.All(q.Options, o => Assert.Contains(o.Text, pool)); // every option is verbatim source text
        }

        // Stored with provenance and versions.
        var stored = await factory.WithDbAsync(db => db.QuranQuizQuestions.Where(q => quiz.Questions.Select(x => x.Id).Contains(q.Id)).ToListAsync());
        Assert.All(stored, q =>
        {
            Assert.Equal(QuizQuestionProvenance.SourceDerived, q.Provenance);
            Assert.Equal(QuizQuestionStatus.AutoValidated, q.Status);
            Assert.Equal(quiz.Text.ContentVersionId, q.TextVersionId);
            Assert.Equal((QuizGenerator.Key, QuizGenerator.Version), (q.SourceKey, q.SourceVersion));
            Assert.True(q.Surah == 112 && q.AyahFrom >= 1 && q.AyahTo <= 4);
        });
    }

    [Fact]
    public async Task Score_is_correct_and_reproducible_from_stored_answers()
    {
        var (token, _) = await UserAsync();
        var quiz = await CreateAsync(token, new { surah = 2, fromAyah = 1, toAyah = 5 });
        var scored = quiz.Questions.Count(q => q.Scored);
        Assert.True(scored >= 3);

        var (status, result) = await SendAsync(HttpMethod.Post, $"{Quizzes}/{quiz.Id}/submit", token, await AnswersAsync(quiz, correctChoices: 2, selfReported: true));

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(QuizAttemptStatus.Submitted, result!.Status);
        Assert.Equal(2, result.Score!.Correct);
        Assert.Equal(scored, result.Score.Scored);
        Assert.Equal(2, result.Score.Written);
        Assert.True(result.SelfReportedReading);
        Assert.Null(result.Task);
        var shortAnswer = result.Questions.Single(q => q.Type == QuizQuestionType.ShortAnswer);
        Assert.Null(shortAnswer.Answer!.IsCorrect); // written answers are never auto-scored
        Assert.Equal("My own words.", shortAnswer.Answer.Text);
        Assert.False(string.IsNullOrWhiteSpace(shortAnswer.ReferenceAnswer));
        Assert.All(result.Questions.Where(q => q.Scored), q => Assert.Single(q.Options, o => o.IsCorrect == true));

        var recomputed = await factory.WithDbAsync(async db =>
        {
            var attempt = await db.QuranQuizAttempts.Include(a => a.Answers).SingleAsync(a => a.Id == quiz.Id);
            var ids = attempt.Answers.Select(a => a.QuestionId).ToList();
            var questions = await db.QuranQuizQuestions.Include(q => q.Options).Where(q => ids.Contains(q.Id)).ToDictionaryAsync(q => q.Id);
            return (Stored: (attempt.CorrectCount, attempt.ScoredCount), Again: QuizScoring.Score(attempt.Answers, questions));
        });
        Assert.Equal((recomputed.Again.Correct, recomputed.Again.Scored), (recomputed.Stored.CorrectCount!.Value, recomputed.Stored.ScoredCount!.Value));
    }

    [Fact]
    public async Task Explanations_come_verbatim_from_the_approved_translation_and_its_notes_after_submission()
    {
        var (token, _) = await UserAsync("bn");
        var quiz = await CreateAsync(token, new { surah = 2, fromAyah = 1, toAyah = 5 });
        Assert.All(quiz.Questions, q => Assert.Null(q.Explanation)); // nothing revealed before submission

        var result = (await SendAsync(HttpMethod.Post, $"{Quizzes}/{quiz.Id}/submit", token, await AnswersAsync(quiz, correctChoices: 0))).Quiz!;

        var rows = await factory.WithDbAsync(db => db.QuranTranslations
            .Where(t => t.TranslationVersionId == quiz.Translation.ContentVersionId && t.SurahNumber == 2 && t.AyahNumber <= 5)
            .ToDictionaryAsync(t => $"2:{t.AyahNumber}"));
        Assert.Equal("bn", result.Language);
        foreach (var q in result.Questions)
        {
            var e = q.Explanation!;
            Assert.Equal("source", e.Kind);
            Assert.Null(e.ReviewedText);
            Assert.Equal(quiz.Translation.Attribution, e.Attribution);
            Assert.NotEmpty(e.Ayahs);
            Assert.All(e.Ayahs, a =>
            {
                Assert.Equal(rows[a.Reference].Text, a.Translation);
                Assert.Equal(rows[a.Reference].Footnotes, a.Footnotes);
            });
        }

        var meaning = result.Questions.First(q => q.Type == QuizQuestionType.MeaningComprehension);
        Assert.Equal([meaning.Reference], meaning.Explanation!.Ayahs.Select(a => a.Reference));
        var chosen = meaning.Options.Single(o => o.Id == meaning.Answer!.SelectedOptionId);
        Assert.Equal(chosen.Reference, meaning.Explanation.ChosenReference); // wrong choice: says which ayah it belongs to
    }

    [Fact]
    public async Task Duplicate_submission_returns_the_same_result_and_different_answers_conflict()
    {
        var (token, _) = await UserAsync();
        var quiz = await CreateAsync(token, new { surah = 113, fromAyah = 1, toAyah = 5 });
        var body = await AnswersAsync(quiz, correctChoices: 1);

        // Two identical submissions at the same time, then a retry.
        var results = await Task.WhenAll(
            SendAsync(HttpMethod.Post, $"{Quizzes}/{quiz.Id}/submit", token, body),
            SendAsync(HttpMethod.Post, $"{Quizzes}/{quiz.Id}/submit", token, body));
        var retry = await SendAsync(HttpMethod.Post, $"{Quizzes}/{quiz.Id}/submit", token, body);
        var different = await SendAsync(HttpMethod.Post, $"{Quizzes}/{quiz.Id}/submit", token, await AnswersAsync(quiz, correctChoices: 0));

        Assert.All(results, r => Assert.Equal(HttpStatusCode.OK, r.Status));
        Assert.Equal(HttpStatusCode.OK, retry.Status);
        Assert.Equal(1, retry.Quiz!.Score!.Correct);
        Assert.Equal(results[0].Quiz!.SubmittedAtUtc, retry.Quiz.SubmittedAtUtc);
        Assert.Equal(HttpStatusCode.Conflict, different.Status);
    }

    [Fact]
    public async Task Self_assessment_is_only_after_submission_and_never_changes_the_score()
    {
        var (token, _) = await UserAsync();
        var quiz = await CreateAsync(token, new { surah = 1, fromAyah = 1, toAyah = 7 });
        var shortAnswer = quiz.Questions.Single(q => q.Type == QuizQuestionType.ShortAnswer);
        var path = $"{Quizzes}/{quiz.Id}/answers/{shortAnswer.Id}/self-assessment";

        Assert.Equal(HttpStatusCode.Conflict, (await SendAsync(HttpMethod.Put, path, token, new { assessment = "Matches" })).Status);
        var submitted = (await SendAsync(HttpMethod.Post, $"{Quizzes}/{quiz.Id}/submit", token, await AnswersAsync(quiz, 1))).Quiz!;
        var (status, assessed) = await SendAsync(HttpMethod.Put, path, token, new { assessment = "Partly" });
        var choice = quiz.Questions.First(q => q.Scored);
        var wrongKind = await SendAsync(HttpMethod.Put, $"{Quizzes}/{quiz.Id}/answers/{choice.Id}/self-assessment", token, new { assessment = "Matches" });

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(SelfAssessment.Partly, assessed!.Questions.Single(q => q.Id == shortAnswer.Id).Answer!.SelfAssessment);
        Assert.Equal(submitted.Score, assessed.Score);
        Assert.Equal(HttpStatusCode.BadRequest, wrongKind.Status);
    }

    [Fact]
    public async Task Bangla_quiz_uses_the_approved_bangla_translation()
    {
        var (token, _) = await UserAsync("bn");

        var quiz = await CreateAsync(token, new { surah = 112, fromAyah = 1, toAyah = 4 });

        Assert.Equal("bn", quiz.Language);
        Assert.Equal("quranenc.bengali_rwwad", quiz.Translation.SourceKey);
        var bn = await factory.WithDbAsync(db => db.QuranTranslations.Where(t => t.TranslationVersionId == quiz.Translation.ContentVersionId && t.SurahNumber == 112).Select(t => t.Text).ToListAsync());
        Assert.All(quiz.Questions.Where(q => q.OptionKind == "translation").SelectMany(q => q.Options), o => Assert.Contains(o.Text, bn));
    }

    [Theory]
    [InlineData(2, 1, 11, HttpStatusCode.BadRequest)]   // more than 10 ayahs
    [InlineData(2, 5, 4, HttpStatusCode.BadRequest)]    // reversed
    [InlineData(115, 1, 2, HttpStatusCode.BadRequest)]  // no such surah
    [InlineData(112, 4, 5, HttpStatusCode.NotFound)]    // past the end of the surah
    public async Task Invalid_ranges_are_rejected(int surah, int from, int to, HttpStatusCode expected)
    {
        var (token, _) = await UserAsync();
        Assert.Equal(expected, (await SendAsync(HttpMethod.Post, Quizzes, token, new { surah, fromAyah = from, toAyah = to })).Status);
    }

    [Fact]
    public async Task Requests_without_a_range_or_with_an_unavailable_translation_are_rejected()
    {
        var (token, _) = await UserAsync();
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(HttpMethod.Post, Quizzes, token, new { surah = 2 })).Status);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(HttpMethod.Post, Quizzes, token, new { surah = 2, fromAyah = 1, toAyah = 2, language = "ar" })).Status);
    }

    [Fact]
    public async Task Invalid_answers_are_rejected_and_quizzes_are_private()
    {
        var (token, _) = await UserAsync();
        var (otherToken, _) = await UserAsync();
        var quiz = await CreateAsync(token, new { surah = 2, fromAyah = 1, toAyah = 3 });
        var choices = quiz.Questions.Where(q => q.Scored).ToList();

        var foreignOption = await SendAsync(HttpMethod.Post, $"{Quizzes}/{quiz.Id}/submit", token,
            new { answers = new[] { new { questionId = choices[0].Id, optionId = (Guid?)choices[1].Options[0].Id, text = (string?)null } } });
        var tooLong = await SendAsync(HttpMethod.Post, $"{Quizzes}/{quiz.Id}/submit", token,
            new { answers = new[] { new { questionId = quiz.Questions[^1].Id, optionId = (Guid?)null, text = (string?)new string('x', 1001) } } });

        Assert.Equal(HttpStatusCode.BadRequest, foreignOption.Status);
        Assert.Equal(HttpStatusCode.BadRequest, tooLong.Status);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(HttpMethod.Get, $"{Quizzes}/{quiz.Id}", otherToken)).Status);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(HttpMethod.Post, $"{Quizzes}/{quiz.Id}/submit", otherToken, await AnswersAsync(quiz, 1))).Status);
        Assert.Equal(QuizAttemptStatus.Open, (await SendAsync(HttpMethod.Get, $"{Quizzes}/{quiz.Id}", token)).Quiz!.Status);

        using var anonymous = await _api.SendAsync(HttpMethod.Post, Quizzes, null, new { surah = 2, fromAyah = 1, toAyah = 2 });
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
    }

    [Fact]
    public async Task Task_quiz_uses_the_assigned_ayahs_and_records_verification_evidence_separately()
    {
        var (token, userId) = await UserAsync();
        var taskId = await SeedQuizTaskAsync(userId, "quran:2:6-10");

        var quiz = await CreateAsync(token, new { dailyTaskId = taskId, surah = 1, fromAyah = 1, toAyah = 2 }); // the task's range wins
        var again = await CreateAsync(token, new { dailyTaskId = taskId }, HttpStatusCode.OK);

        Assert.Equal("2:6-10", quiz.Reference);
        Assert.Equal(quiz.Id, again.Id);
        Assert.All(quiz.Questions, q => Assert.StartsWith("2:", q.Reference, StringComparison.Ordinal));

        // The app recorded part of the passage on screen today.
        using (var session = await _api.SendAsync(HttpMethod.Post, "/api/v1/quran/reading-sessions", token,
                   new { id = Guid.NewGuid(), startSurah = 2, startAyah = 1, endSurah = 2, endAyah = 7, durationSeconds = 90 }))
        {
            Assert.Equal(HttpStatusCode.OK, session.StatusCode);
        }

        var (status, result) = await SendAsync(HttpMethod.Post, $"{Quizzes}/{quiz.Id}/submit", token, await AnswersAsync(quiz, correctChoices: 1, selfReported: true));
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(new QuizTaskLinkDto(taskId, true, true), result!.Task);

        using var taskResponse = await _api.SendAsync(HttpMethod.Get, $"/api/v1/tasks/{taskId}", token);
        var task = (await taskResponse.Content.ReadFromJsonAsync<DailyTaskDto>(ApiClient.Json))!;
        Assert.Equal(TaskDisplayStatus.Completed, task.Status);
        Assert.Equal("quran:2:6-10", task.ContentReference);
        Assert.Equal(VerificationStatus.QuizCompleted, task.VerificationStatus);
        var v = task.Verification!;
        Assert.Equal(CompletionMethod.QuizBased, v.Method);
        Assert.Equal(quiz.Id, v.QuizAttemptId);
        Assert.Equal((1, result.Score!.Scored), (v.QuizCorrect!.Value, v.QuizScored!.Value));
        Assert.True(v.ReadingRecorded);
        Assert.True(v.SelfReportedReading);
    }

    [Fact]
    public async Task Without_reading_in_the_app_the_task_records_that_no_reading_was_seen()
    {
        var (token, userId) = await UserAsync();
        var taskId = await SeedQuizTaskAsync(userId, "quran:3:1-3");
        var quiz = await CreateAsync(token, new { dailyTaskId = taskId });

        var result = (await SendAsync(HttpMethod.Post, $"{Quizzes}/{quiz.Id}/submit", token, await AnswersAsync(quiz, correctChoices: 0))).Quiz!;

        Assert.Equal(new QuizTaskLinkDto(taskId, true, false), result.Task);
        var v = await factory.WithDbAsync(db => db.DailyTasks.Where(t => t.Id == taskId).Select(t => t.Verification).SingleAsync());
        Assert.Equal((VerificationStatus.QuizCompleted, false, (bool?)null, 0), (v!.Status, v.ReadingRecorded!.Value, v.SelfReportedReading, v.QuizCorrect!.Value));
    }

    [Fact]
    public async Task Finished_tasks_and_other_users_tasks_cannot_start_a_quiz()
    {
        var (token, userId) = await UserAsync();
        var (otherToken, _) = await UserAsync();
        var taskId = await SeedQuizTaskAsync(userId, "quran:4:1-2");

        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(HttpMethod.Post, Quizzes, otherToken, new { dailyTaskId = taskId })).Status);
        using (var skip = await _api.SendAsync(HttpMethod.Post, $"/api/v1/tasks/{taskId}/skip", token))
        {
            Assert.Equal(HttpStatusCode.OK, skip.StatusCode);
        }

        Assert.Equal(HttpStatusCode.Conflict, (await SendAsync(HttpMethod.Post, Quizzes, token, new { dailyTaskId = taskId })).Status);
    }

    [Fact]
    public async Task Next_passage_follows_the_latest_reading_position()
    {
        var (token, userId) = await UserAsync();
        using var scope = factory.Services.CreateAsyncScope();
        var service = scope.ServiceProvider.GetRequiredService<TaskService>();

        Assert.Equal(new QuranRange(1, 1, 5), await service.NextQuranPassageAsync(userId, 5, CancellationToken.None));

        using (await _api.SendAsync(HttpMethod.Post, "/api/v1/quran/reading-sessions", token,
                   new { id = Guid.NewGuid(), startSurah = 2, startAyah = 1, endSurah = 2, endAyah = 10, durationSeconds = 60 }))
        {
        }

        Assert.Equal(new QuranRange(2, 11, 15), await service.NextQuranPassageAsync(userId, 5, CancellationToken.None));

        using (await _api.SendAsync(HttpMethod.Post, "/api/v1/quran/reading-sessions", token,
                   new { id = Guid.NewGuid(), startSurah = 1, startAyah = 5, endSurah = 1, endAyah = 7, durationSeconds = 60 }))
        {
        }

        Assert.Equal(new QuranRange(2, 1, 5), await service.NextQuranPassageAsync(userId, 5, CancellationToken.None));
    }

    [Fact]
    public async Task Reviewed_bank_questions_join_quizzes_on_their_verses_and_invalid_banks_are_refused()
    {
        var (token, _) = await UserAsync();
        var key = $"test.fixture-{Guid.NewGuid():N}";
        BankQuestionDefinition Definition(int version, string? reviewer, string prompt) => new(
            key, version, QuizQuestionType.MainLesson, QuizQuestionStatus.Approved, reviewer, "TEST FIXTURE", 108, 1, 2, "en", prompt, null,
            [new("Placeholder A", true), new("Placeholder B", false), new("Placeholder C", false)], "TEST FIXTURE reviewed explanation");

        var invalid = await Assert.ThrowsAsync<ContentFormatException>(() => factory.WithDbAsync(db =>
            QuizBankSeeder.SeedAsync(db, TimeProvider.System, [Definition(1, "Integration test reviewer", "TEST FIXTURE prompt"), Definition(2, null, "TEST FIXTURE prompt v2")])));
        Assert.Contains("reviewer", invalid.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, await factory.WithDbAsync(db => db.QuranQuizQuestions.CountAsync(q => q.SourceKey == key))); // nothing written

        Assert.Equal(1, await factory.WithDbAsync(db => QuizBankSeeder.SeedAsync(db, TimeProvider.System, [Definition(1, "Integration test reviewer", "TEST FIXTURE prompt")])));
        Assert.Equal(0, await factory.WithDbAsync(db => QuizBankSeeder.SeedAsync(db, TimeProvider.System, [Definition(1, "Integration test reviewer", "TEST FIXTURE prompt")])));

        var quiz = await CreateAsync(token, new { surah = 108, fromAyah = 1, toAyah = 3 });
        var bank = quiz.Questions.Single(q => q.Provenance == QuizQuestionProvenance.ReviewedBank);
        Assert.Equal(("TEST FIXTURE prompt", "text", "108:1-2"), (bank.PromptText, bank.OptionKind, bank.Reference));
        Assert.Equal(QuizQuestionType.PracticalReflection, quiz.Questions[^1].Type);

        // After submission the reviewer's explanation is shown with the reviewer's name.
        var reviewed = (await SendAsync(HttpMethod.Post, $"{Quizzes}/{quiz.Id}/submit", token, await AnswersAsync(quiz, 1))).Quiz!
            .Questions.Single(q => q.Provenance == QuizQuestionProvenance.ReviewedBank).Explanation!;
        Assert.Equal(("reviewed", "TEST FIXTURE reviewed explanation", "Integration test reviewer"), (reviewed.Kind, reviewed.ReviewedText, reviewed.ReviewedBy));

        // A new reviewed version retires the old one.
        Assert.Equal(1, await factory.WithDbAsync(db => QuizBankSeeder.SeedAsync(db, TimeProvider.System, [Definition(2, "Integration test reviewer", "TEST FIXTURE prompt v2")])));
        var statuses = await factory.WithDbAsync(db => db.QuranQuizQuestions.Where(q => q.SourceKey == key).OrderBy(q => q.SourceVersion).Select(q => q.Status).ToListAsync());
        Assert.Equal([QuizQuestionStatus.Retired, QuizQuestionStatus.Approved], statuses);

        // Other ranges and languages never get it.
        var elsewhere = await CreateAsync(token, new { surah = 108, fromAyah = 2, toAyah = 3 });
        var bangla = await CreateAsync(token, new { surah = 108, fromAyah = 1, toAyah = 3, language = "bn" });
        Assert.DoesNotContain(elsewhere.Questions, q => q.Provenance == QuizQuestionProvenance.ReviewedBank);
        Assert.DoesNotContain(bangla.Questions, q => q.Provenance == QuizQuestionProvenance.ReviewedBank);
    }

    [Fact]
    public async Task History_lists_the_users_quizzes_newest_first()
    {
        var (token, _) = await UserAsync();
        var first = await CreateAsync(token, new { surah = 103, fromAyah = 1, toAyah = 3 });
        var second = await CreateAsync(token, new { surah = 105, fromAyah = 1, toAyah = 5 });

        using var response = await _api.SendAsync(HttpMethod.Get, Quizzes, token);
        var list = (await response.Content.ReadFromJsonAsync<List<QuizSummaryDto>>(ApiClient.Json))!;

        Assert.Equal([second.Id, first.Id], list.Select(q => q.Id));
        Assert.Equal("105:1-5", list[0].Reference);
    }
}
