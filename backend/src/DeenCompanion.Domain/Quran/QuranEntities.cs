namespace DeenCompanion.Domain.Quran;

/// <summary>Fixed facts of the Hafs count used by every approved source (validation only).</summary>
public static class QuranReference
{
    public const int SurahCount = 114;
    public const int AyahCount = 6236;

    public static bool IsValidSurah(int surah) => surah is >= 1 and <= SurahCount;
}

public enum RevelationType
{
    Meccan = 1,
    Medinan = 2,
}

/// <summary>Surah metadata from the text source's metadata file (Tanzil quran-data).</summary>
public sealed class QuranSurah
{
    private QuranSurah()
    {
    }

    public QuranSurah(Guid textVersionId, int number, string arabicName, string transliteratedName, string englishName,
        int ayahCount, RevelationType revelationType, int revelationOrder)
    {
        TextVersionId = textVersionId;
        Number = number;
        ArabicName = arabicName;
        TransliteratedName = transliteratedName;
        EnglishName = englishName;
        AyahCount = ayahCount;
        RevelationType = revelationType;
        RevelationOrder = revelationOrder;
    }

    public Guid TextVersionId { get; private set; }

    public int Number { get; private set; }

    public string ArabicName { get; private set; } = string.Empty;

    public string TransliteratedName { get; private set; } = string.Empty;

    public string EnglishName { get; private set; } = string.Empty;

    public int AyahCount { get; private set; }

    public RevelationType RevelationType { get; private set; }

    public int RevelationOrder { get; private set; }
}

/// <summary>One verse of the Arabic text, stored exactly as provided by the source.</summary>
public sealed class QuranAyah
{
    private QuranAyah()
    {
    }

    public QuranAyah(Guid textVersionId, int surahNumber, int ayahNumber, string text, string? bismillah)
    {
        TextVersionId = textVersionId;
        SurahNumber = surahNumber;
        AyahNumber = ayahNumber;
        Text = text;
        Bismillah = bismillah;
    }

    public Guid TextVersionId { get; private set; }

    public int SurahNumber { get; private set; }

    public int AyahNumber { get; private set; }

    /// <summary>Verbatim source text. Never generated, normalised or edited.</summary>
    public string Text { get; private set; } = string.Empty;

    /// <summary>The source's separate Bismillah line shown before the first ayah of a surah, if any (verbatim).</summary>
    public string? Bismillah { get; private set; }
}

/// <summary>A translation of one ayah from one translation version, verbatim (with the publisher's footnotes).</summary>
public sealed class QuranTranslationText
{
    private QuranTranslationText()
    {
    }

    public QuranTranslationText(Guid translationVersionId, int surahNumber, int ayahNumber, string text, string? footnotes)
    {
        TranslationVersionId = translationVersionId;
        SurahNumber = surahNumber;
        AyahNumber = ayahNumber;
        Text = text;
        Footnotes = footnotes;
    }

    public Guid TranslationVersionId { get; private set; }

    public int SurahNumber { get; private set; }

    public int AyahNumber { get; private set; }

    public string Text { get; private set; } = string.Empty;

    public string? Footnotes { get; private set; }
}

/// <summary>
/// A user's bookmark on a stable reference (surah:ayah), independent of the
/// content version so it survives source updates. One per user and ayah.
/// </summary>
public sealed class QuranBookmark
{
    public const int NoteMaxLength = 300;

    private QuranBookmark()
    {
    }

    public QuranBookmark(Guid userId, int surahNumber, int ayahNumber, string? note, DateTimeOffset nowUtc)
    {
        if (note is { Length: > NoteMaxLength })
        {
            throw new ArgumentException("Note is too long.", nameof(note));
        }

        Id = Guid.NewGuid();
        UserId = userId;
        SurahNumber = surahNumber;
        AyahNumber = ayahNumber;
        Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        CreatedAtUtc = nowUtc;
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public int SurahNumber { get; private set; }

    public int AyahNumber { get; private set; }

    public string? Note { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }
}

/// <summary>
/// App-recorded reading activity: which range the reader showed and for how
/// long. This is evidence of the app being open on a passage, not proof of
/// attentive reading (plan §2.4). The client supplies the id so retries are
/// idempotent; later updates extend the same session.
/// </summary>
public sealed class QuranReadingSession
{
    public const int MaxDurationSeconds = 6 * 60 * 60;

    private QuranReadingSession()
    {
    }

    public QuranReadingSession(Guid id, Guid userId, Guid textVersionId, DateOnly localDate, DateTimeOffset startedAtUtc)
    {
        Id = id;
        UserId = userId;
        TextVersionId = textVersionId;
        LocalDate = localDate;
        StartedAtUtc = startedAtUtc;
        LastActivityAtUtc = startedAtUtc;
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public Guid TextVersionId { get; private set; }

    public DateOnly LocalDate { get; private set; }

    public int StartSurah { get; private set; }

    public int StartAyah { get; private set; }

    public int EndSurah { get; private set; }

    public int EndAyah { get; private set; }

    public int DurationSeconds { get; private set; }

    public DateTimeOffset StartedAtUtc { get; private set; }

    public DateTimeOffset LastActivityAtUtc { get; private set; }

    public byte[] RowVersion { get; private set; } = [];

    public void Record(int startSurah, int startAyah, int endSurah, int endAyah, int durationSeconds, DateTimeOffset nowUtc)
    {
        if ((endSurah, endAyah).CompareTo((startSurah, startAyah)) < 0)
        {
            throw new ArgumentException("The end of the range is before its start.");
        }

        if (durationSeconds is < 0 or > MaxDurationSeconds)
        {
            throw new ArgumentOutOfRangeException(nameof(durationSeconds));
        }

        // Duration never decreases for the same session (retries may arrive out of order).
        DurationSeconds = Math.Max(DurationSeconds, durationSeconds);
        StartSurah = startSurah;
        StartAyah = startAyah;
        EndSurah = endSurah;
        EndAyah = endAyah;
        LastActivityAtUtc = nowUtc > LastActivityAtUtc ? nowUtc : LastActivityAtUtc;
    }
}
