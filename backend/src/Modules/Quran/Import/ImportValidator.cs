using DeenCompanion.Domain.Quran;

namespace DeenCompanion.Modules.Quran.Import;

/// <summary>
/// Integrity checks run before anything is written. A production import must
/// be the complete Quran (114 surahs, 6236 ayahs, contiguous numbering that
/// matches the metadata); fixtures may be partial but must still be consistent.
/// </summary>
public static class ImportValidator
{
    public static IReadOnlyList<string> ValidateText(ParsedText text, IReadOnlyList<ParsedSurahMeta> metadata, bool requireComplete)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(metadata);
        var errors = new List<string>();

        if (metadata.Select(m => m.Number).Distinct().Count() != metadata.Count)
        {
            errors.Add("Metadata lists a surah more than once.");
        }

        var expected = metadata.ToDictionary(m => m.Number, m => m.AyahCount);
        var bySurah = text.Ayahs.GroupBy(a => a.Surah).ToDictionary(g => g.Key, g => g.Select(a => a.Ayah).ToList());

        foreach (var (surah, ayahs) in bySurah)
        {
            if (!QuranReference.IsValidSurah(surah))
            {
                errors.Add($"Surah {surah} is outside 1–114.");
                continue;
            }

            if (ayahs.Count != ayahs.Distinct().Count())
            {
                errors.Add($"Surah {surah} has duplicate ayah numbers.");
            }

            if (!ayahs.Order().SequenceEqual(Enumerable.Range(1, ayahs.Count)))
            {
                errors.Add($"Surah {surah} ayah numbers are not contiguous from 1.");
            }

            if (!expected.TryGetValue(surah, out var count))
            {
                errors.Add($"Surah {surah} is missing from the metadata.");
            }
            else if (count != ayahs.Count)
            {
                errors.Add($"Surah {surah} has {ayahs.Count} ayahs; metadata says {count}.");
            }
        }

        if (text.Ayahs.Any(a => string.IsNullOrWhiteSpace(a.Text)))
        {
            errors.Add("Some ayahs have empty text.");
        }

        if (requireComplete)
        {
            if (metadata.Count != QuranReference.SurahCount || bySurah.Count != QuranReference.SurahCount)
            {
                errors.Add($"Expected {QuranReference.SurahCount} surahs (metadata {metadata.Count}, text {bySurah.Count}).");
            }

            if (text.Ayahs.Count != QuranReference.AyahCount || metadata.Sum(m => m.AyahCount) != QuranReference.AyahCount)
            {
                errors.Add($"Expected {QuranReference.AyahCount} ayahs (text {text.Ayahs.Count}, metadata {metadata.Sum(m => m.AyahCount)}).");
            }
        }

        return errors;
    }

    /// <summary>A translation must cover exactly the references of the text it is paired with.</summary>
    public static IReadOnlyList<string> ValidateTranslation(ParsedTranslationFile translation, ISet<(int Surah, int Ayah)> textReferences)
    {
        ArgumentNullException.ThrowIfNull(translation);
        ArgumentNullException.ThrowIfNull(textReferences);
        var errors = new List<string>();
        var refs = translation.Rows.Select(r => (r.Surah, r.Ayah)).ToList();

        if (refs.Count != refs.Distinct().Count())
        {
            errors.Add("Translation has duplicate references.");
        }

        var extra = refs.Where(r => !textReferences.Contains(r)).Take(5).ToList();
        if (extra.Count > 0)
        {
            errors.Add($"Translation has references not in the text: {string.Join(", ", extra.Select(r => $"{r.Surah}:{r.Ayah}"))}");
        }

        var missing = textReferences.Except(refs).Take(5).ToList();
        if (missing.Count > 0)
        {
            errors.Add($"Translation is missing references: {string.Join(", ", missing.Select(r => $"{r.Surah}:{r.Ayah}"))}");
        }

        if (translation.Rows.Any(r => string.IsNullOrWhiteSpace(r.Text)))
        {
            errors.Add("Some translation rows are empty.");
        }

        return errors;
    }
}
