using System.Globalization;
using System.Text;
using DeenCompanion.Domain.Quran;
using DeenCompanion.Domain.Tasks;
using DeenCompanion.Modules.Quran;
using DeenCompanion.Modules.Quran.Import;
using DeenCompanion.Modules.Quran.Quiz;

namespace DeenCompanion.UnitTests;

/// <summary>
/// Quiz rules. Synthetic content is PLACEHOLDER text only ("نص اختباري" = "test text",
/// "Placeholder meaning n"), never real Quran text or translation. One test runs
/// the generator over the real approved files and only compares against them.
/// </summary>
internal static class QuizFixtures
{
    public static readonly DateTimeOffset Now = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);
    public static readonly Guid TextVersion = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
    public static readonly Guid TranslationVersion = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000002");
    public static readonly QuizGenerator.Context Context = new(TextVersion, TranslationVersion, "en", Now);

    /// <summary>A placeholder surah of <paramref name="count"/> distinct ayahs.</summary>
    public static List<SourceAyah> Surah(int count) =>
        Enumerable.Range(1, count)
            .Select(n => new SourceAyah(n, $"نص اختباري {n.ToString(CultureInfo.InvariantCulture)}", $"Placeholder meaning {n.ToString(CultureInfo.InvariantCulture)}"))
            .ToList();

    public static QuranQuizQuestion Choice(QuranRange subject, int correctIndex = 0, int options = 4) =>
        QuranQuizQuestion.SourceDerived(
            QuizQuestionType.MeaningComprehension, subject, TextVersion, TranslationVersion, "en", QuizGenerator.PromptMeaning, null,
            Enumerable.Range(0, options).Select(i => new QuizOptionDefinition($"Placeholder option {i}", i == correctIndex, subject.Surah, i + 1)),
            QuizGenerator.Key, QuizGenerator.Version, Now);

    public static QuranQuizQuestion Written(QuranRange subject) =>
        QuranQuizQuestion.SourceDerived(
            QuizQuestionType.ShortAnswer, subject, TextVersion, TranslationVersion, "en", QuizGenerator.PromptOwnWords, "Placeholder meaning 1",
            [], QuizGenerator.Key, QuizGenerator.Version, Now);

    public static QuranQuizAttempt Attempt(QuranRange range, Guid? taskId = null) =>
        new(Guid.NewGuid(), taskId, range, "en", TextVersion, TranslationVersion, QuizGenerator.Version, new DateOnly(2026, 12, 4), Now);
}

public sealed class QuranRangeTests
{
    [Theory]
    [InlineData("quran:112:1-4", 112, 1, 4)]
    [InlineData("quran:2:255", 2, 255, 255)]
    public void Parses_exact_references(string reference, int surah, int from, int to)
    {
        Assert.True(QuranRange.TryParse(reference, out var range));
        Assert.Equal(new QuranRange(surah, from, to), range);
        Assert.Equal(range, QuranRange.TryParse(range.ToReference(), out var again) ? again : default);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("app:prayer")]
    [InlineData("quran:115:1-2")]
    [InlineData("quran:2:5-3")]
    [InlineData("quran:2:0-3")]
    [InlineData("quran:next-passage:5")]
    [InlineData("quran:2:1-x")]
    public void Rejects_malformed_references(string? reference) => Assert.False(QuranRange.TryParse(reference, out _));

    [Theory]
    [InlineData("quran:next-passage:5", true, 5)]
    [InlineData("quran:next-passage:0", false, 0)]
    [InlineData("quran:next-passage:21", false, 21)]
    [InlineData("quran:112:1-4", false, 0)]
    public void Reads_next_passage_rules(string rule, bool valid, int length)
    {
        Assert.Equal(valid, QuranRange.TryParseNextPassageRule(rule, out var parsed));
        if (valid)
        {
            Assert.Equal(length, parsed);
        }
    }

    private static int Count(int surah) => surah switch { 1 => 7, 2 => 286, 113 => 5, 114 => 6, _ => 10 };

    [Fact]
    public void Next_passage_starts_at_the_beginning_without_a_position() =>
        Assert.Equal(new QuranRange(1, 1, 5), QuranRange.NextPassage(null, 5, Count));

    [Fact]
    public void Next_passage_continues_and_stops_at_the_end_of_the_surah()
    {
        Assert.Equal(new QuranRange(2, 11, 15), QuranRange.NextPassage((2, 10), 5, Count));
        Assert.Equal(new QuranRange(1, 6, 7), QuranRange.NextPassage((1, 5), 5, Count));
    }

    [Fact]
    public void Next_passage_moves_to_the_next_surah_and_wraps_after_the_last()
    {
        Assert.Equal(new QuranRange(2, 1, 5), QuranRange.NextPassage((1, 7), 5, Count));
        Assert.Equal(new QuranRange(1, 1, 5), QuranRange.NextPassage((114, 6), 5, Count));
    }

    [Fact]
    public void Overlap_detects_reading_of_any_assigned_ayah()
    {
        var range = new QuranRange(2, 10, 14);
        Assert.True(range.Overlaps(2, 1, 2, 10));
        Assert.True(range.Overlaps(2, 14, 2, 20));
        Assert.True(range.Overlaps(1, 3, 2, 12));
        Assert.False(range.Overlaps(2, 15, 2, 20));
        Assert.False(range.Overlaps(3, 1, 3, 5));
    }
}

public sealed class QuizGeneratorTests
{
    private static Dictionary<int, SourceAyah> ByNumber(IEnumerable<SourceAyah> s) => s.ToDictionary(a => a.Ayah);

    [Fact]
    public void Same_seed_gives_the_same_quiz()
    {
        var surah = QuizFixtures.Surah(20);
        var range = new QuranRange(9, 3, 8);

        var a = QuizGenerator.Generate(range, surah, 42, QuizFixtures.Context);
        var b = QuizGenerator.Generate(range, surah, 42, QuizFixtures.Context);

        static string Shape(IEnumerable<QuranQuizQuestion> qs) =>
            string.Join("|", qs.Select(q => $"{q.Type}:{q.PromptKey}:{q.Subject}:{string.Join(",", q.Options.Select(o => o.Text))}"));
        Assert.Equal(Shape(a), Shape(b));
    }

    [Fact]
    public void Builds_the_expected_question_types_for_a_range()
    {
        var range = new QuranRange(9, 3, 8);

        var questions = QuizGenerator.Generate(range, QuizFixtures.Surah(20), 7, QuizFixtures.Context);

        Assert.Equal(3, questions.Count(q => q.Type == QuizQuestionType.MeaningComprehension));
        Assert.Single(questions, q => q.Type == QuizQuestionType.MultipleChoice && q.PromptKey == QuizGenerator.PromptNextAyah);
        Assert.Single(questions, q => q.Type == QuizQuestionType.ShortAnswer);
        Assert.Equal(QuizQuestionType.PracticalReflection, questions[^1].Type);
        Assert.DoesNotContain(questions, q => q.Type == QuizQuestionType.MainLesson);
        Assert.All(questions, q => Assert.Equal(QuizQuestionStatus.AutoValidated, q.Status));
        Assert.All(questions, q => Assert.True(q.IsServable));
        Assert.All(questions, q => Assert.Equal(QuizQuestionProvenance.SourceDerived, q.Provenance));
    }

    [Fact]
    public void Every_question_maps_to_the_quiz_verses_and_copies_the_source_exactly()
    {
        var surah = QuizFixtures.Surah(12);
        var source = ByNumber(surah);
        var range = new QuranRange(9, 4, 7);

        foreach (var seed in Enumerable.Range(0, 50))
        {
            foreach (var q in QuizGenerator.Generate(range, surah, seed, QuizFixtures.Context))
            {
                Assert.True(q.Surah == range.Surah && q.AyahFrom >= range.From && q.AyahTo <= range.To, $"{q.Subject} outside {range}");
                foreach (var o in q.Options)
                {
                    var expected = q.PromptKey == QuizGenerator.PromptNextAyah ? source[o.SourceAyah!.Value].Arabic : source[o.SourceAyah!.Value].Translation;
                    Assert.Equal(expected, o.Text);
                }

                switch (q.PromptKey)
                {
                    case QuizGenerator.PromptMeaning:
                        Assert.Equal(q.AyahFrom, q.Options.Single(o => o.IsCorrect).SourceAyah);
                        break;
                    case QuizGenerator.PromptNextAyah:
                        Assert.Equal(q.AyahFrom + 1, q.Options.Single(o => o.IsCorrect).SourceAyah);
                        break;
                    case QuizGenerator.PromptOwnWords:
                        Assert.Equal(source[q.AyahFrom].Translation, q.ReferenceAnswer);
                        break;
                }
            }
        }
    }

    [Fact]
    public void A_single_ayah_quiz_has_no_next_ayah_question()
    {
        var questions = QuizGenerator.Generate(new QuranRange(9, 5, 5), QuizFixtures.Surah(8), 1, QuizFixtures.Context);

        Assert.DoesNotContain(questions, q => q.PromptKey == QuizGenerator.PromptNextAyah);
        Assert.Single(questions, q => q.Type == QuizQuestionType.MeaningComprehension);
    }

    [Fact]
    public void Repeated_ayahs_are_never_offered_as_distractors_for_each_other()
    {
        // Ayahs 2, 4 and 6 repeat the same placeholder text and translation (like a refrain).
        var surah = QuizFixtures.Surah(10)
            .Select(a => a.Ayah % 2 == 0 && a.Ayah <= 6 ? a with { Arabic = "نص مكرر", Translation = "Repeated placeholder" } : a)
            .ToList();

        foreach (var seed in Enumerable.Range(0, 30))
        {
            foreach (var q in QuizGenerator.Generate(new QuranRange(9, 1, 6), surah, seed, QuizFixtures.Context).Where(q => q.Options.Count > 0))
            {
                Assert.Equal(q.Options.Count, q.Options.Select(o => o.Text).Distinct().Count());
                Assert.Single(q.Options, o => o.IsCorrect);
            }
        }
    }

    [Fact]
    public void Skips_a_choice_question_when_the_surah_has_too_little_distinct_text()
    {
        var questions = QuizGenerator.Generate(new QuranRange(9, 1, 2), QuizFixtures.Surah(2), 3, QuizFixtures.Context);

        Assert.DoesNotContain(questions, q => q.IsScored);
        Assert.Contains(questions, q => q.Type == QuizQuestionType.ShortAnswer);
    }

    [Fact]
    public void Verification_rejects_an_option_that_differs_from_the_source()
    {
        var surah = QuizFixtures.Surah(6);
        var question = QuranQuizQuestion.SourceDerived(
            QuizQuestionType.MeaningComprehension, new QuranRange(9, 1, 1), QuizFixtures.TextVersion, QuizFixtures.TranslationVersion, "en",
            QuizGenerator.PromptMeaning, null,
            [
                new QuizOptionDefinition("Placeholder meaning 1 (edited)", true, 9, 1),
                new QuizOptionDefinition("Placeholder meaning 2", false, 9, 2),
                new QuizOptionDefinition("Placeholder meaning 3", false, 9, 3),
            ],
            QuizGenerator.Key, QuizGenerator.Version, QuizFixtures.Now);

        Assert.Throws<InvalidQuizQuestionException>(() => QuizGenerator.VerifyAgainstSource(question, ByNumber(surah)));
    }

    [Fact]
    public void Verification_rejects_a_correct_answer_that_is_not_the_subject()
    {
        var surah = QuizFixtures.Surah(6);
        var question = QuranQuizQuestion.SourceDerived(
            QuizQuestionType.MeaningComprehension, new QuranRange(9, 1, 1), QuizFixtures.TextVersion, QuizFixtures.TranslationVersion, "en",
            QuizGenerator.PromptMeaning, null,
            [
                new QuizOptionDefinition("Placeholder meaning 1", false, 9, 1),
                new QuizOptionDefinition("Placeholder meaning 2", true, 9, 2),
                new QuizOptionDefinition("Placeholder meaning 3", false, 9, 3),
            ],
            QuizGenerator.Key, QuizGenerator.Version, QuizFixtures.Now);

        Assert.Throws<InvalidQuizQuestionException>(() => QuizGenerator.VerifyAgainstSource(question, ByNumber(surah)));
    }

    /// <summary>
    /// Runs the generator over every surah of the real approved files (Tanzil +
    /// QuranEnc English) and checks every option against the files themselves.
    /// </summary>
    [Fact]
    public void Generates_valid_source_mapped_questions_for_every_surah_of_the_approved_content()
    {
        using var textStream = File.OpenRead(Path.Combine(QuranModule.ContentRoot, "tanzil-quran-uthmani-1.1", "quran-uthmani.xml"));
        var text = SourceParsers.ParseTanzilXml(textStream);
        using var csv = File.OpenRead(Path.Combine(QuranModule.ContentRoot, "quranenc-english_saheeh-1.1.2", "english_saheeh_v1.1.2-csv.1.csv"));
        var translation = SourceParsers.ParseQuranEncCsv(csv).Rows.ToDictionary(r => (r.Surah, r.Ayah), r => r.Text);

        foreach (var group in text.Ayahs.GroupBy(a => a.Surah))
        {
            var surah = group.Select(a => new SourceAyah(a.Ayah, a.Text, translation[(a.Surah, a.Ayah)])).ToList();
            var source = surah.ToDictionary(a => a.Ayah);
            var range = new QuranRange(group.Key, 1, Math.Min(5, surah.Count));

            var questions = QuizGenerator.Generate(range, surah, group.Key, QuizFixtures.Context);

            Assert.Contains(questions, q => q.IsScored);
            foreach (var q in questions)
            {
                QuizGenerator.VerifyAgainstSource(q, source);
            }
        }
    }
}

public sealed class QuizQuestionValidationTests
{
    private static readonly QuranRange Subject = new(9, 1, 1);

    private static QuranQuizQuestion Meaning(params QuizOptionDefinition[] options) =>
        QuranQuizQuestion.SourceDerived(
            QuizQuestionType.MeaningComprehension, Subject, QuizFixtures.TextVersion, QuizFixtures.TranslationVersion, "en",
            QuizGenerator.PromptMeaning, null, options, QuizGenerator.Key, QuizGenerator.Version, QuizFixtures.Now);

    [Fact]
    public void Choice_questions_need_exactly_one_correct_option() =>
        Assert.Throws<InvalidQuizQuestionException>(() => Meaning(new("A", true), new("B", true), new("C", false)));

    [Fact]
    public void Choice_questions_need_a_correct_option() =>
        Assert.Throws<InvalidQuizQuestionException>(() => Meaning(new("A", false), new("B", false), new("C", false)));

    [Fact]
    public void Choice_questions_need_distinct_options() =>
        Assert.Throws<InvalidQuizQuestionException>(() => Meaning(new("A", true), new("A", false), new("C", false)));

    [Fact]
    public void Choice_questions_need_at_least_three_options() =>
        Assert.Throws<InvalidQuizQuestionException>(() => Meaning(new("A", true), new("B", false)));

    [Fact]
    public void Empty_options_are_rejected() =>
        Assert.Throws<InvalidQuizQuestionException>(() => Meaning(new("A", true), new(" ", false), new("C", false)));

    [Fact]
    public void Short_answers_need_the_reference_translation() =>
        Assert.Throws<InvalidQuizQuestionException>(() => QuranQuizQuestion.SourceDerived(
            QuizQuestionType.ShortAnswer, Subject, QuizFixtures.TextVersion, QuizFixtures.TranslationVersion, "en", QuizGenerator.PromptOwnWords,
            null, [], QuizGenerator.Key, QuizGenerator.Version, QuizFixtures.Now));

    [Fact]
    public void Written_questions_cannot_have_options() =>
        Assert.Throws<InvalidQuizQuestionException>(() => QuranQuizQuestion.SourceDerived(
            QuizQuestionType.PracticalReflection, Subject, QuizFixtures.TextVersion, null, "en", QuizGenerator.PromptReflection,
            null, [new("A", true)], QuizGenerator.Key, QuizGenerator.Version, QuizFixtures.Now));

    [Fact]
    public void Main_lesson_questions_cannot_be_generated() =>
        Assert.Throws<InvalidQuizQuestionException>(() => QuranQuizQuestion.SourceDerived(
            QuizQuestionType.MainLesson, Subject, QuizFixtures.TextVersion, QuizFixtures.TranslationVersion, "en", "lesson", null,
            [new("A", true), new("B", false), new("C", false)], QuizGenerator.Key, QuizGenerator.Version, QuizFixtures.Now));

    [Fact]
    public void Questions_must_refer_to_a_valid_range() =>
        Assert.Throws<InvalidQuizQuestionException>(() => QuizFixtures.Written(new QuranRange(115, 1, 1)));

    [Fact]
    public void Bank_questions_cannot_be_approved_without_a_reviewer() =>
        Assert.Throws<InvalidQuizQuestionException>(() => QuranQuizQuestion.FromBank(
            "test.lesson", 1, QuizQuestionType.MainLesson, QuizQuestionStatus.Approved, null, Subject, QuizFixtures.TextVersion, null, "en",
            "Placeholder prompt", null, [new("A", true), new("B", false), new("C", false)], QuizFixtures.Now));

    [Fact]
    public void Approved_bank_choice_questions_need_a_reviewed_explanation()
    {
        Assert.Throws<InvalidQuizQuestionException>(() => QuranQuizQuestion.FromBank(
            "test.lesson", 1, QuizQuestionType.MainLesson, QuizQuestionStatus.Approved, "Test Reviewer", Subject, QuizFixtures.TextVersion, null, "en",
            "Placeholder prompt", null, [new("A", true), new("B", false), new("C", false)], QuizFixtures.Now));
        Assert.Throws<InvalidQuizQuestionException>(() => QuranQuizQuestion.FromBank(
            "test.lesson", 1, QuizQuestionType.MainLesson, QuizQuestionStatus.Approved, "Test Reviewer", Subject, QuizFixtures.TextVersion, null, "en",
            "Placeholder prompt", null, [new("A", true), new("B", false), new("C", false)], QuizFixtures.Now, new string('x', 2001)));
    }

    [Fact]
    public void Draft_bank_questions_are_stored_but_never_servable()
    {
        var draft = QuranQuizQuestion.FromBank(
            "test.lesson", 1, QuizQuestionType.MainLesson, QuizQuestionStatus.Draft, null, Subject, QuizFixtures.TextVersion, null, "en",
            "Placeholder prompt", null, [new("A", true), new("B", false), new("C", false)], QuizFixtures.Now);
        var approved = QuranQuizQuestion.FromBank(
            "test.lesson", 2, QuizQuestionType.MainLesson, QuizQuestionStatus.Approved, "Test Reviewer", Subject, QuizFixtures.TextVersion, null, "en",
            "Placeholder prompt", null, [new("A", true), new("B", false), new("C", false)], QuizFixtures.Now, "Placeholder reviewed explanation");

        Assert.False(draft.IsServable);
        Assert.True(approved.IsServable);
        approved.Retire();
        Assert.False(approved.IsServable);
    }
}

public sealed class QuizAttemptTests
{
    private static readonly QuranRange Range = new(9, 1, 3);

    private static (QuranQuizAttempt Attempt, Dictionary<Guid, QuranQuizQuestion> Questions) Make()
    {
        var questions = new List<QuranQuizQuestion>
        {
            QuizFixtures.Choice(new QuranRange(9, 1, 1), correctIndex: 0),
            QuizFixtures.Choice(new QuranRange(9, 2, 2), correctIndex: 2),
            QuizFixtures.Choice(new QuranRange(9, 3, 3), correctIndex: 1),
            QuizFixtures.Written(new QuranRange(9, 2, 2)),
        };
        var attempt = QuizFixtures.Attempt(Range);
        attempt.SetQuestions(questions);
        return (attempt, questions.ToDictionary(q => q.Id));
    }

    private static SubmittedAnswer Pick(QuranQuizQuestion q, int index) => new(q.Id, q.Options[index].Id, null);

    [Fact]
    public void Scores_one_point_per_correct_choice_and_never_scores_written_answers()
    {
        var (attempt, questions) = Make();
        var q = questions.Values.ToList();

        attempt.Submit(questions, [Pick(q[0], 0), Pick(q[1], 0), Pick(q[2], 1), new(q[3].Id, null, "  my own words  ")], selfReportedReading: true, QuizFixtures.Now);

        Assert.Equal(QuizAttemptStatus.Submitted, attempt.Status);
        Assert.Equal(2, attempt.CorrectCount);
        Assert.Equal(3, attempt.ScoredCount);
        Assert.True(attempt.SelfReportedReading);
        var written = attempt.Answers.Single(a => a.QuestionId == q[3].Id);
        Assert.Null(written.IsCorrect);
        Assert.Equal("my own words", written.TextAnswer);
    }

    [Fact]
    public void Unanswered_choice_questions_count_as_not_correct()
    {
        var (attempt, questions) = Make();
        var q = questions.Values.ToList();

        attempt.Submit(questions, [Pick(q[0], 0)], null, QuizFixtures.Now);

        Assert.Equal(1, attempt.CorrectCount);
        Assert.Equal(3, attempt.ScoredCount);
    }

    [Fact]
    public void Score_is_reproducible_from_the_stored_answers()
    {
        var (attempt, questions) = Make();
        var q = questions.Values.ToList();
        attempt.Submit(questions, [Pick(q[0], 0), Pick(q[1], 2), Pick(q[2], 0)], null, QuizFixtures.Now);

        var recomputed = QuizScoring.Score(attempt.Answers, questions);

        Assert.Equal((attempt.CorrectCount!.Value, attempt.ScoredCount!.Value), recomputed);
        Assert.Equal(QuranQuizAttempt.ScoringVersion, attempt.ScoringVersionUsed);
    }

    [Fact]
    public void A_quiz_is_submitted_once_and_identical_repeats_are_recognised()
    {
        var (attempt, questions) = Make();
        var q = questions.Values.ToList();
        List<SubmittedAnswer> answers = [Pick(q[0], 0), Pick(q[1], 1), new(q[3].Id, null, "text")];
        attempt.Submit(questions, answers, true, QuizFixtures.Now);

        Assert.Throws<QuizAlreadySubmittedException>(() => attempt.Submit(questions, answers, true, QuizFixtures.Now));
        Assert.True(attempt.IsSameSubmission(answers, true));
        Assert.True(attempt.IsSameSubmission([answers[2], answers[1], answers[0]], true));
        Assert.False(attempt.IsSameSubmission([Pick(q[0], 1), answers[1], answers[2]], true));
        Assert.False(attempt.IsSameSubmission(answers, false));
    }

    [Fact]
    public void Answers_must_belong_to_the_question_and_match_its_kind()
    {
        var (attempt, questions) = Make();
        var q = questions.Values.ToList();

        Assert.Throws<InvalidQuizAnswerException>(() => attempt.Submit(questions, [new(q[0].Id, q[1].Options[0].Id, null)], null, QuizFixtures.Now));
        Assert.Throws<InvalidQuizAnswerException>(() => attempt.Submit(questions, [new(q[0].Id, null, "text")], null, QuizFixtures.Now));
        Assert.Throws<InvalidQuizAnswerException>(() => attempt.Submit(questions, [new(q[3].Id, q[0].Options[0].Id, null)], null, QuizFixtures.Now));
        Assert.Throws<InvalidQuizAnswerException>(() => attempt.Submit(questions, [Pick(q[0], 0), Pick(q[0], 1)], null, QuizFixtures.Now));
        Assert.Throws<InvalidQuizAnswerException>(() => attempt.Submit(questions, [new(Guid.NewGuid(), null, null)], null, QuizFixtures.Now));
        Assert.Equal(QuizAttemptStatus.Open, attempt.Status);
    }

    [Fact]
    public void Only_short_answers_are_self_assessed()
    {
        var (attempt, questions) = Make();
        var q = questions.Values.ToList();
        attempt.Submit(questions, [], null, QuizFixtures.Now);

        attempt.Answers.Single(a => a.QuestionId == q[3].Id).Assess(q[3], SelfAssessment.Partly);

        Assert.Equal(SelfAssessment.Partly, attempt.Answers.Single(a => a.QuestionId == q[3].Id).SelfAssessment);
        Assert.Throws<InvalidQuizAnswerException>(() => attempt.Answers.Single(a => a.QuestionId == q[0].Id).Assess(q[0], SelfAssessment.Matches));
        Assert.Equal(0, attempt.CorrectCount); // self-assessment never changes the score
    }

    [Fact]
    public void Questions_must_be_about_the_quiz_verses_and_servable()
    {
        var attempt = QuizFixtures.Attempt(Range);
        Assert.Throws<InvalidQuizQuestionException>(() => attempt.SetQuestions([QuizFixtures.Choice(new QuranRange(9, 4, 4))]));
        Assert.Throws<InvalidQuizQuestionException>(() => attempt.SetQuestions([QuizFixtures.Choice(new QuranRange(10, 1, 1))]));

        var draft = QuranQuizQuestion.FromBank(
            "test.lesson", 1, QuizQuestionType.MainLesson, QuizQuestionStatus.Draft, null, new QuranRange(9, 1, 1), QuizFixtures.TextVersion, null,
            "en", "Placeholder prompt", null, [new("A", true), new("B", false), new("C", false)], QuizFixtures.Now);
        Assert.Throws<InvalidQuizQuestionException>(() => attempt.SetQuestions([draft]));
    }

    [Theory]
    [InlineData(1, 11)]
    [InlineData(5, 4)]
    public void A_quiz_covers_one_to_ten_ayahs(int from, int to) =>
        Assert.Throws<InvalidQuizQuestionException>(() => QuizFixtures.Attempt(new QuranRange(2, from, to)));
}

public sealed class QuizTaskVerificationTests
{
    private static readonly DateOnly Today = new(2026, 12, 4);

    private static TaskTemplate QuizTemplate()
    {
        var template = new TaskTemplate("quran.read-passage-quiz", QuizFixtures.Now);
        template.ApplyVersion(new TaskTemplateDefinition(
            template.Key, 1, TaskCategory.Quran, TaskType.Quiz, CompletionMethod.QuizBased, 10, TaskDifficulty.Easy, ScheduledWindow.Anytime,
            "quran:next-passage:5", TemplateContentKind.Religious, TemplateReviewStatus.Approved, "Test Reviewer", null,
            new Dictionary<string, TaskText> { ["en"] = new("Placeholder title", "Placeholder instructions") }), QuizFixtures.Now);
        return template;
    }

    [Fact]
    public void A_passage_task_needs_an_exact_assigned_range()
    {
        Assert.Throws<InvalidOperationException>(() => new DailyTask(Guid.NewGuid(), Today, QuizTemplate(), 0, false, QuizFixtures.Now));

        var task = new DailyTask(Guid.NewGuid(), Today, QuizTemplate(), 0, false, QuizFixtures.Now, "quran:2:6-10");
        Assert.Equal("quran:2:6-10", task.ContentReference);
    }

    [Fact]
    public void Quiz_completion_records_score_reading_and_self_report_separately()
    {
        var task = new DailyTask(Guid.NewGuid(), Today, QuizTemplate(), 0, false, QuizFixtures.Now, "quran:2:6-10");
        var attemptId = Guid.NewGuid();

        task.CompleteWithQuiz(Today, new QuizEvidence(attemptId, 2, 4, ReadingRecorded: false, SelfReportedReading: true), QuizFixtures.Now);

        Assert.Equal(DailyTaskStatus.Completed, task.Status);
        Assert.Equal(CompletionMethod.QuizBased, task.Completion!.Method);
        var v = task.Verification!;
        Assert.Equal(VerificationStatus.QuizCompleted, v.Status);
        Assert.Equal(CompletionMethod.QuizBased, v.Method);
        Assert.Equal(attemptId, v.QuizAttemptId);
        Assert.Equal((2, 4), (v.QuizCorrect, v.QuizScored));
        Assert.False(v.ReadingRecorded);
        Assert.True(v.SelfReportedReading);
    }

    [Fact]
    public void A_finished_or_past_task_cannot_be_completed_by_quiz()
    {
        var task = new DailyTask(Guid.NewGuid(), Today, QuizTemplate(), 0, false, QuizFixtures.Now, "quran:2:6-10");
        var evidence = new QuizEvidence(Guid.NewGuid(), 1, 1, true, null);

        Assert.Throws<TaskNotActionableException>(() => task.CompleteWithQuiz(Today.AddDays(1), evidence, QuizFixtures.Now));
        task.Skip(Today, QuizFixtures.Now);
        Assert.Throws<TaskNotActionableException>(() => task.CompleteWithQuiz(Today, evidence, QuizFixtures.Now));
    }

    [Fact]
    public void An_impossible_score_is_rejected()
    {
        var task = new DailyTask(Guid.NewGuid(), Today, QuizTemplate(), 0, false, QuizFixtures.Now, "quran:2:6-10");
        Assert.Throws<ArgumentOutOfRangeException>(() => task.CompleteWithQuiz(Today, new QuizEvidence(Guid.NewGuid(), 5, 4, true, null), QuizFixtures.Now));
    }
}

public sealed class QuizBankTests
{
    private static readonly Dictionary<int, int> Counts = new() { [9] = 10 };
    private static readonly Dictionary<string, Guid> Translations = new() { ["en"] = QuizFixtures.TranslationVersion };

    private static BankQuestionDefinition Valid() => new(
        "test.lesson", 1, QuizQuestionType.MainLesson, QuizQuestionStatus.Approved, "Test Reviewer", null, 9, 1, 3, "en",
        "Placeholder prompt", null, [new("A", true), new("B", false), new("C", false)], "Placeholder reviewed explanation");

    private static QuranQuizQuestion Build(BankQuestionDefinition d) =>
        QuizBankSeeder.Build(d, QuizFixtures.TextVersion, Counts, Translations, QuizFixtures.Now);

    [Fact]
    public void Valid_reviewed_questions_are_built() => Assert.True(Build(Valid()).IsServable);

    [Fact]
    public void Invalid_bank_content_is_refused()
    {
        Assert.Throws<ContentFormatException>(() => Build(Valid() with { ReviewedBy = null }));
        Assert.Throws<ContentFormatException>(() => Build(Valid() with { AyahTo = 11 }));
        Assert.Throws<ContentFormatException>(() => Build(Valid() with { Surah = 10 }));
        Assert.Throws<ContentFormatException>(() => Build(Valid() with { Language = "fr" }));
        Assert.Throws<ContentFormatException>(() => Build(Valid() with { Status = QuizQuestionStatus.AutoValidated }));
        Assert.Throws<ContentFormatException>(() => Build(Valid() with { Options = [new("A", true), new("B", true), new("C", false)] }));
        Assert.Throws<ContentFormatException>(() => Build(Valid() with { Prompt = "" }));
        Assert.Throws<ContentFormatException>(() => Build(Valid() with { Key = "" }));
        Assert.Throws<ContentFormatException>(() => Build(Valid() with { Explanation = null }));
    }

    [Fact]
    public void Unknown_types_in_the_file_are_refused()
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("""{ "questions": [ { "key": "x", "version": 1, "type": "Opinion" } ] }"""));
        Assert.Throws<ContentFormatException>(() => QuizBankSeeder.Parse(stream));
    }

    [Fact]
    public void The_shipped_bank_parses_and_approves_nothing_without_a_reviewer()
    {
        using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Seed", "quran-quiz-questions.json"));
        var questions = QuizBankSeeder.Parse(stream);

        Assert.DoesNotContain(questions, q => q.Status == QuizQuestionStatus.Approved && string.IsNullOrWhiteSpace(q.ReviewedBy));
    }
}
