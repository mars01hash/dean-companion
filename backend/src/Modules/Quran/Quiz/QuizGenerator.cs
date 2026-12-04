using DeenCompanion.Domain.Quran;

namespace DeenCompanion.Modules.Quran.Quiz;

/// <summary>One ayah of a surah with its approved translation, as stored (verbatim).</summary>
internal sealed record SourceAyah(int Ayah, string Arabic, string Translation);

/// <summary>
/// Builds quiz questions mechanically from the approved Arabic text and the
/// approved translation of the exact quiz range (D-061). It never writes
/// religious content: every option is a verbatim copy of an ayah or of its
/// approved translation, and the correct answer follows from the source
/// itself. Interpretation questions (main lesson) only come from the reviewed
/// bank. Deterministic for a given seed.
/// </summary>
internal static class QuizGenerator
{
    public const string Key = "source-derived";
    public const int Version = 1;
    public const int MaxMeaningQuestions = 3;
    public const int Distractors = 3;

    public const string PromptMeaning = "meaning-of-ayah";
    public const string PromptNextAyah = "next-ayah";
    public const string PromptOwnWords = "own-words";
    public const string PromptReflection = "reflection";

    public sealed record Context(Guid TextVersionId, Guid TranslationVersionId, string Language, DateTimeOffset NowUtc);

    /// <param name="surah">Every ayah of the range's surah (distractors come from the same surah).</param>
    public static List<QuranQuizQuestion> Generate(QuranRange range, IReadOnlyList<SourceAyah> surah, int seed, Context context)
    {
        ArgumentNullException.ThrowIfNull(surah);
        ArgumentNullException.ThrowIfNull(context);
        var byNumber = surah.ToDictionary(a => a.Ayah);
        var inRange = Enumerable.Range(range.From, range.Length).Select(n => byNumber.TryGetValue(n, out var a)
            ? a
            : throw new InvalidQuizQuestionException($"Ayah {range.Surah}:{n} is missing from the source.")).ToList();

        var random = new DeterministicRandom(seed);
        var questions = new List<QuranQuizQuestion>();

        // 1. Meaning comprehension: pick the approved translation of the ayah.
        var meaningCount = range.Length == 1 ? 1 : Math.Min(MaxMeaningQuestions, range.Length - 1);
        var meaningSubjects = random.Shuffle(inRange).Take(meaningCount).OrderBy(a => a.Ayah).ToList();
        foreach (var subject in meaningSubjects)
        {
            var distractors = random.Shuffle(surah.Where(a =>
                    a.Ayah != subject.Ayah
                    && !string.Equals(a.Arabic, subject.Arabic, StringComparison.Ordinal) // repeated ayahs would be ambiguous
                    && !string.Equals(a.Translation, subject.Translation, StringComparison.Ordinal)))
                .DistinctBy(a => a.Translation, StringComparer.Ordinal)
                .Take(Distractors)
                .ToList();
            if (distractors.Count < QuranQuizQuestion.MinOptions - 1)
            {
                continue; // not enough distinct material in this surah: skip rather than weaken the question
            }

            var options = random.Shuffle(distractors.Select(d => new QuizOptionDefinition(d.Translation, false, range.Surah, d.Ayah))
                .Append(new QuizOptionDefinition(subject.Translation, true, range.Surah, subject.Ayah)));
            questions.Add(QuranQuizQuestion.SourceDerived(
                QuizQuestionType.MeaningComprehension, new QuranRange(range.Surah, subject.Ayah, subject.Ayah), context.TextVersionId,
                context.TranslationVersionId, context.Language, PromptMeaning, null, options, Key, Version, context.NowUtc));
        }

        // 2. Multiple choice: which ayah comes next (both ayahs inside the range).
        if (range.Length >= 2)
        {
            var first = inRange[random.Next(range.Length - 1)];
            var next = byNumber[first.Ayah + 1];
            var distractors = random.Shuffle(surah.Where(a =>
                    a.Ayah != first.Ayah && a.Ayah != next.Ayah
                    && !string.Equals(a.Arabic, next.Arabic, StringComparison.Ordinal)
                    && !string.Equals(a.Arabic, first.Arabic, StringComparison.Ordinal)))
                .DistinctBy(a => a.Arabic, StringComparer.Ordinal)
                .Take(Distractors)
                .ToList();
            if (distractors.Count >= QuranQuizQuestion.MinOptions - 1)
            {
                var options = random.Shuffle(distractors.Select(d => new QuizOptionDefinition(d.Arabic, false, range.Surah, d.Ayah))
                    .Append(new QuizOptionDefinition(next.Arabic, true, range.Surah, next.Ayah)));
                questions.Add(QuranQuizQuestion.SourceDerived(
                    QuizQuestionType.MultipleChoice, new QuranRange(range.Surah, first.Ayah, next.Ayah), context.TextVersionId,
                    null, context.Language, PromptNextAyah, null, options, Key, Version, context.NowUtc));
            }
        }

        // 3. Short answer in the user's own words, compared afterwards with the approved translation (never auto-scored).
        var unused = inRange.Where(a => meaningSubjects.All(m => m.Ayah != a.Ayah)).ToList();
        var ownWords = unused.Count > 0 ? unused[random.Next(unused.Count)] : inRange[random.Next(inRange.Count)];
        questions.Add(QuranQuizQuestion.SourceDerived(
            QuizQuestionType.ShortAnswer, new QuranRange(range.Surah, ownWords.Ayah, ownWords.Ayah), context.TextVersionId,
            context.TranslationVersionId, context.Language, PromptOwnWords, ownWords.Translation, [], Key, Version, context.NowUtc));

        // 4. Private practical reflection on the whole range (never scored).
        questions.Add(QuranQuizQuestion.SourceDerived(
            QuizQuestionType.PracticalReflection, range, context.TextVersionId, null, context.Language, PromptReflection, null, [], Key,
            Version, context.NowUtc));

        foreach (var question in questions)
        {
            VerifyAgainstSource(question, byNumber);
        }

        return questions;
    }

    /// <summary>
    /// Validation required before any generated question is used: every option
    /// and reference text must be an exact copy of the source ayah it claims
    /// to come from, and the correct option must be the subject's own text.
    /// </summary>
    public static void VerifyAgainstSource(QuranQuizQuestion question, IReadOnlyDictionary<int, SourceAyah> surah)
    {
        ArgumentNullException.ThrowIfNull(question);
        ArgumentNullException.ThrowIfNull(surah);
        question.Validate();
        var arabicOptions = question.PromptKey == PromptNextAyah;
        foreach (var option in question.Options)
        {
            if (option.SourceSurah != question.Surah || option.SourceAyah is not { } ayah || !surah.TryGetValue(ayah, out var source))
            {
                throw new InvalidQuizQuestionException("Every option must come from an ayah of the same surah.");
            }

            var expected = arabicOptions ? source.Arabic : source.Translation;
            if (!string.Equals(option.Text, expected, StringComparison.Ordinal))
            {
                throw new InvalidQuizQuestionException($"Option text differs from the source at {question.Surah}:{ayah}.");
            }
        }

        var correctAyah = question.Options.SingleOrDefault(o => o.IsCorrect)?.SourceAyah;
        var ok = question.PromptKey switch
        {
            PromptMeaning => correctAyah == question.AyahFrom,
            PromptNextAyah => correctAyah == question.AyahFrom + 1 && question.AyahTo == question.AyahFrom + 1,
            PromptOwnWords => string.Equals(question.ReferenceAnswer, surah[question.AyahFrom].Translation, StringComparison.Ordinal),
            PromptReflection => true,
            _ => false,
        };
        if (!ok)
        {
            throw new InvalidQuizQuestionException("The correct answer does not follow from the source.");
        }
    }

    /// <summary>Stable seed from an id (independent of runtime hashing and Random implementation).</summary>
    public static int SeedFrom(Guid id) => BitConverter.ToInt32(id.ToByteArray(), 0);

    /// <summary>SplitMix-style generator: the same seed gives the same quiz on every runtime.</summary>
    private sealed class DeterministicRandom(int seed)
    {
        private ulong _state = unchecked((ulong)seed * 0x9E3779B97F4A7C15UL + 0x632BE59BD9B4E019UL);

        public int Next(int maxExclusive)
        {
            unchecked
            {
                _state += 0x9E3779B97F4A7C15UL;
                var z = _state;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                z ^= z >> 31;
                return (int)(z % (ulong)maxExclusive);
            }
        }

        public List<T> Shuffle<T>(IEnumerable<T> items)
        {
            var list = items.ToList();
            for (var i = list.Count - 1; i > 0; i--)
            {
                var j = Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }

            return list;
        }
    }
}
