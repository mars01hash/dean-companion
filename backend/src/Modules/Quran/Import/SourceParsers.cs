using System.Globalization;
using System.Text;
using System.Xml;
using DeenCompanion.Domain.Quran;

namespace DeenCompanion.Modules.Quran.Import;

public sealed record ParsedAyah(int Surah, int Ayah, string Text, string? Bismillah);

public sealed record ParsedSurahMeta(int Number, int AyahCount, string ArabicName, string TransliteratedName, string EnglishName,
    RevelationType RevelationType, int RevelationOrder);

public sealed record ParsedTranslation(int Surah, int Ayah, string Text, string? Footnotes);

public sealed record ParsedText(string Notice, IReadOnlyList<ParsedAyah> Ayahs);

public sealed record ParsedTranslationFile(string Notice, IReadOnlyList<ParsedTranslation> Rows);

public sealed class ContentFormatException(string message) : FormatException(message);

/// <summary>
/// Parsers for the approved source formats. They read text exactly as stored
/// in the file (XML/CSV decoding only) and never alter it. DTDs are
/// prohibited because downloaded files are untrusted input.
/// </summary>
public static class SourceParsers
{
    private static XmlReader SafeReader(Stream stream) => XmlReader.Create(stream, new XmlReaderSettings
    {
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null,
        IgnoreWhitespace = true,
    });

    /// <summary>Tanzil XML: &lt;quran&gt;&lt;sura index name&gt;&lt;aya index text [bismillah]/&gt;… plus a leading copyright comment.</summary>
    public static ParsedText ParseTanzilXml(Stream stream)
    {
        var notice = string.Empty;
        var ayahs = new List<ParsedAyah>();
        var surah = 0;
        using var reader = SafeReader(stream);
        while (reader.Read())
        {
            switch (reader.NodeType)
            {
                case XmlNodeType.Comment when notice.Length == 0:
                    notice = reader.Value.Trim();
                    break;
                case XmlNodeType.Element when reader.Name == "sura":
                    surah = RequiredInt(reader, "index");
                    break;
                case XmlNodeType.Element when reader.Name == "aya":
                    if (surah == 0)
                    {
                        throw new ContentFormatException("<aya> outside <sura>.");
                    }

                    ayahs.Add(new ParsedAyah(surah, RequiredInt(reader, "index"),
                        reader.GetAttribute("text") ?? throw new ContentFormatException($"Ayah {surah}:? has no text."),
                        reader.GetAttribute("bismillah")));
                    break;
            }
        }

        return new ParsedText(notice, ayahs);
    }

    /// <summary>Tanzil quran-data.xml: &lt;suras&gt;&lt;sura index ayas name tname ename type order/&gt;.</summary>
    public static IReadOnlyList<ParsedSurahMeta> ParseTanzilMetadata(Stream stream)
    {
        var surahs = new List<ParsedSurahMeta>();
        using var reader = SafeReader(stream);
        var inSuras = false;
        while (reader.Read())
        {
            if (reader.NodeType == XmlNodeType.Element && reader.Name == "suras")
            {
                inSuras = true;
            }
            else if (reader.NodeType == XmlNodeType.EndElement && reader.Name == "suras")
            {
                inSuras = false;
            }
            else if (inSuras && reader.NodeType == XmlNodeType.Element && reader.Name == "sura")
            {
                var type = reader.GetAttribute("type");
                surahs.Add(new ParsedSurahMeta(
                    RequiredInt(reader, "index"),
                    RequiredInt(reader, "ayas"),
                    reader.GetAttribute("name") ?? string.Empty,
                    reader.GetAttribute("tname") ?? string.Empty,
                    reader.GetAttribute("ename") ?? string.Empty,
                    type == "Medinan" ? RevelationType.Medinan : type == "Meccan" ? RevelationType.Meccan
                        : throw new ContentFormatException($"Unknown revelation type '{type}'."),
                    RequiredInt(reader, "order")));
            }
        }

        return surahs;
    }

    /// <summary>
    /// QuranEnc CSV: first record = "Translation Info" block (kept as the notice),
    /// then the header "id,sura,aya,translation,footnotes", then one row per ayah.
    /// </summary>
    public static ParsedTranslationFile ParseQuranEncCsv(Stream stream)
    {
        using var text = new StreamReader(stream, Encoding.UTF8);
        var records = ReadCsv(text.ReadToEnd());
        if (records.Count < 2)
        {
            throw new ContentFormatException("CSV has no data.");
        }

        var notice = records[0][0].Trim();
        var header = records[1];
        var expected = new[] { "id", "sura", "aya", "translation", "footnotes" };
        if (!header.Take(expected.Length).SequenceEqual(expected, StringComparer.Ordinal))
        {
            throw new ContentFormatException($"Unexpected CSV header: {string.Join(",", header)}");
        }

        var rows = records.Skip(2)
            .Where(r => r.Count > 1 || (r.Count == 1 && r[0].Length > 0))
            .Select(r => r.Count < 4
                ? throw new ContentFormatException($"Malformed CSV row: {string.Join(",", r)}")
                : new ParsedTranslation(Int(r[1]), Int(r[2]), r[3], r.Count > 4 && r[4].Length > 0 ? r[4] : null))
            .ToList();
        return new ParsedTranslationFile(notice, rows);
    }

    /// <summary>RFC 4180 reader: quoted fields may contain commas, newlines and doubled quotes.</summary>
    internal static List<List<string>> ReadCsv(string content)
    {
        var records = new List<List<string>>();
        var record = new List<string>();
        var field = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < content.Length; i++)
        {
            var c = content[i];
            if (quoted)
            {
                if (c == '"' && i + 1 < content.Length && content[i + 1] == '"')
                {
                    field.Append('"');
                    i++;
                }
                else if (c == '"')
                {
                    quoted = false;
                }
                else
                {
                    field.Append(c);
                }
            }
            else if (c == '"')
            {
                quoted = true;
            }
            else if (c == ',')
            {
                record.Add(field.ToString());
                field.Clear();
            }
            else if (c == '\n' || c == '\r')
            {
                if (c == '\r' && i + 1 < content.Length && content[i + 1] == '\n')
                {
                    i++;
                }

                record.Add(field.ToString());
                field.Clear();
                records.Add(record);
                record = [];
            }
            else
            {
                field.Append(c);
            }
        }

        if (quoted)
        {
            throw new ContentFormatException("Unterminated quoted CSV field.");
        }

        if (field.Length > 0 || record.Count > 0)
        {
            record.Add(field.ToString());
            records.Add(record);
        }

        return records;
    }

    private static int RequiredInt(XmlReader reader, string attribute) =>
        Int(reader.GetAttribute(attribute) ?? throw new ContentFormatException($"<{reader.Name}> is missing '{attribute}'."));

    private static int Int(string value) =>
        int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var n)
            ? n
            : throw new ContentFormatException($"'{value}' is not a valid number.");
}
