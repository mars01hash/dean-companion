using System.Text.Json;
using System.Text.Json.Serialization;
using DeenCompanion.Domain.Content;
using DeenCompanion.Domain.Quran;
using DeenCompanion.Domain.Users;
using DeenCompanion.Infrastructure.Persistence;
using DeenCompanion.Modules.Quran.Import;
using Microsoft.EntityFrameworkCore;

namespace DeenCompanion.Modules.Quran.Quiz;

public sealed record BankOptionDefinition(string Text, bool Correct);

/// <summary>A reviewed question as written in <c>database/seed/quran-quiz-questions.json</c>.</summary>
public sealed record BankQuestionDefinition(
    string Key,
    int Version,
    QuizQuestionType Type,
    QuizQuestionStatus Status,
    string? ReviewedBy,
    string? ReviewNote,
    int Surah,
    int AyahFrom,
    int AyahTo,
    string Language,
    string Prompt,
    string? ReferenceAnswer,
    IReadOnlyList<BankOptionDefinition>? Options,
    string? Explanation = null);

/// <summary>
/// Imports the reviewed question bank (D-062). Every entry is validated before
/// anything is written: an invalid file is refused as a whole. Versions are
/// immutable — a newer version is added and the older one retired.
/// </summary>
public static class QuizBankSeeder
{
    public static string DefaultPath => Path.Combine(AppContext.BaseDirectory, "Seed", "quran-quiz-questions.json");

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) },
    };

    public static IReadOnlyList<BankQuestionDefinition> Parse(Stream stream)
    {
        try
        {
            var file = JsonSerializer.Deserialize<BankFile>(stream, Json);
            return file?.Questions ?? throw new ContentFormatException("The question bank has no 'questions' list.");
        }
        catch (JsonException ex)
        {
            throw new ContentFormatException($"The question bank is not valid: {ex.Message}");
        }
    }

    /// <summary>Returns the number of question versions added.</summary>
    public static async Task<int> SeedAsync(AppDbContext db, TimeProvider time, string? path = null, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(time);
        await using var stream = File.OpenRead(path ?? DefaultPath);
        return await SeedAsync(db, time, Parse(stream), ct);
    }

    public static async Task<int> SeedAsync(AppDbContext db, TimeProvider time, IReadOnlyList<BankQuestionDefinition> definitions, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(definitions);
        if (definitions.Count == 0)
        {
            return 0;
        }

        var duplicates = definitions.GroupBy(d => (d.Key, d.Version)).Where(g => g.Count() > 1).Select(g => $"{g.Key.Key} v{g.Key.Version}").ToList();
        if (duplicates.Count > 0)
        {
            throw new ContentFormatException($"Duplicate question versions: {string.Join(", ", duplicates)}");
        }

        var text = await db.ContentVersions.AsNoTracking().SingleOrDefaultAsync(v => v.ContentType == ContentType.QuranText && v.IsActive, ct)
            ?? throw new ContentFormatException("No approved Quran text is active; the question bank cannot be validated.");
        var ayahCounts = await db.QuranSurahs.AsNoTracking().Where(s => s.TextVersionId == text.Id).ToDictionaryAsync(s => s.Number, s => s.AyahCount, ct);
        var translations = await db.ContentVersions.AsNoTracking()
            .Where(v => v.ContentType == ContentType.QuranTranslation && v.IsActive)
            .ToDictionaryAsync(v => v.Language, v => v.Id, ct);
        var existing = await db.QuranQuizQuestions
            .Where(q => q.Provenance == QuizQuestionProvenance.ReviewedBank)
            .ToListAsync(ct);

        // Validate everything first; nothing is written if any entry is invalid.
        var now = time.GetUtcNow();
        var toAdd = new List<QuranQuizQuestion>();
        foreach (var d in definitions)
        {
            if (existing.Any(q => q.SourceKey == d.Key && q.SourceVersion == d.Version))
            {
                continue;
            }

            toAdd.Add(Build(d, text.Id, ayahCounts, translations, now));
        }

        foreach (var question in toAdd)
        {
            foreach (var older in existing.Where(q => q.SourceKey == question.SourceKey && q.SourceVersion < question.SourceVersion))
            {
                older.Retire();
            }
        }

        db.QuranQuizQuestions.AddRange(toAdd);
        await db.SaveChangesAsync(ct);
        return toAdd.Count;
    }

    internal static QuranQuizQuestion Build(
        BankQuestionDefinition d, Guid textVersionId, IReadOnlyDictionary<int, int> ayahCounts, IReadOnlyDictionary<string, Guid> translations, DateTimeOffset now)
    {
        string Where() => $"Question '{d.Key}' v{d.Version}";
        if (string.IsNullOrWhiteSpace(d.Key) || d.Key.Length > QuranQuizQuestion.KeyMaxLength || d.Version < 1)
        {
            throw new ContentFormatException("Every question needs a key and a version ≥ 1.");
        }

        if (!SupportedLanguages.IsSupported(d.Language))
        {
            throw new ContentFormatException($"{Where()}: unsupported language '{d.Language}'.");
        }

        if (!ayahCounts.TryGetValue(d.Surah, out var count) || d.AyahFrom < 1 || d.AyahTo < d.AyahFrom || d.AyahTo > count
            || d.AyahTo - d.AyahFrom >= QuranQuizAttempt.MaxAyahs)
        {
            throw new ContentFormatException($"{Where()}: {d.Surah}:{d.AyahFrom}-{d.AyahTo} is not a valid range of at most {QuranQuizAttempt.MaxAyahs} ayahs.");
        }

        try
        {
            return QuranQuizQuestion.FromBank(
                d.Key, d.Version, d.Type, d.Status, d.ReviewedBy, new QuranRange(d.Surah, d.AyahFrom, d.AyahTo), textVersionId,
                translations.TryGetValue(d.Language, out var t) ? t : null, d.Language, d.Prompt, d.ReferenceAnswer,
                (d.Options ?? []).Select(o => new QuizOptionDefinition(o.Text, o.Correct)), now, d.Explanation);
        }
        catch (InvalidQuizQuestionException ex)
        {
            throw new ContentFormatException($"{Where()}: {ex.Message}");
        }
    }

    private sealed record BankFile(IReadOnlyList<BankQuestionDefinition>? Questions);
}
