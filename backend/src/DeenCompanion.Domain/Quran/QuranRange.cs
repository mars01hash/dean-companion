using System.Globalization;

namespace DeenCompanion.Domain.Quran;

/// <summary>
/// An exact, contiguous range of ayahs inside one surah, e.g. 112:1-4.
/// Stored on tasks and quizzes as the content reference "quran:112:1-4".
/// </summary>
public readonly record struct QuranRange(int Surah, int From, int To)
{
    public const string Prefix = "quran:";

    /// <summary>Template rule: assign the next N ayahs after the user's last reading position.</summary>
    public const string NextPassageRulePrefix = "quran:next-passage:";

    public int Length => To - From + 1;

    public bool IsWellFormed => QuranReference.IsValidSurah(Surah) && From >= 1 && To >= From;

    public bool Contains(int surah, int ayah) => surah == Surah && ayah >= From && ayah <= To;

    /// <summary>True when an app-recorded reading range (within one surah) overlaps this range.</summary>
    public bool Overlaps(int startSurah, int startAyah, int endSurah, int endAyah) =>
        (startSurah, startAyah).CompareTo((Surah, To)) <= 0 && (endSurah, endAyah).CompareTo((Surah, From)) >= 0;

    public string ToReference() => string.Create(CultureInfo.InvariantCulture, $"{Prefix}{Surah}:{From}-{To}");

    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{Surah}:{From}-{To}");

    /// <summary>Parses "quran:112:1-4" (a single ayah may be written "quran:2:255").</summary>
    public static bool TryParse(string? reference, out QuranRange range)
    {
        range = default;
        if (reference is null || !reference.StartsWith(Prefix, StringComparison.Ordinal))
        {
            return false;
        }

        var parts = reference[Prefix.Length..].Split(':');
        if (parts.Length != 2 || !TryInt(parts[0], out var surah))
        {
            return false;
        }

        var ayahs = parts[1].Split('-');
        if (ayahs.Length is < 1 or > 2 || !TryInt(ayahs[0], out var from))
        {
            return false;
        }

        var to = from;
        if (ayahs.Length == 2 && !TryInt(ayahs[1], out to))
        {
            return false;
        }

        range = new QuranRange(surah, from, to);
        return range.IsWellFormed;
    }

    /// <summary>Reads the passage length from a template rule such as "quran:next-passage:5".</summary>
    public static bool TryParseNextPassageRule(string? rule, out int length)
    {
        length = 0;
        return rule is not null
               && rule.StartsWith(NextPassageRulePrefix, StringComparison.Ordinal)
               && TryInt(rule[NextPassageRulePrefix.Length..], out length)
               && length is >= 1 and <= 20;
    }

    /// <summary>
    /// The passage after a last reading position: continues in the same surah,
    /// moves to the next surah after its last ayah (114 → 1), and never crosses
    /// a surah boundary. With no position, starts at 1:1.
    /// </summary>
    public static QuranRange NextPassage((int Surah, int Ayah)? lastRead, int length, Func<int, int> ayahCount)
    {
        ArgumentNullException.ThrowIfNull(ayahCount);
        var (surah, ayah) = lastRead is { } last ? (last.Surah, last.Ayah + 1) : (1, 1);
        if (ayah > ayahCount(surah))
        {
            surah = surah == QuranReference.SurahCount ? 1 : surah + 1;
            ayah = 1;
        }

        return new QuranRange(surah, ayah, Math.Min(ayah + length - 1, ayahCount(surah)));
    }

    private static bool TryInt(string s, out int value) =>
        int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out value);
}
