using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using DeenCompanion.Domain.Content;
using DeenCompanion.Domain.Quran;
using DeenCompanion.Modules.Quran;
using DeenCompanion.Modules.Quran.Import;

namespace DeenCompanion.UnitTests;

/// <summary>
/// Parser/validator tests. Synthetic inputs use PLACEHOLDER text only
/// ("نص اختباري" = "test text"), never real Quran text.
/// </summary>
public sealed class SourceParserTests
{
    private static MemoryStream Utf8(string s) => new(Encoding.UTF8.GetBytes(s));

    private const string FixtureXml = """
        <?xml version="1.0" encoding="utf-8" ?>
        <!-- TEST FIXTURE: placeholder text, not Quran -->
        <quran>
          <sura index="1" name="اختبار">
            <aya index="1" text="نص اختباري ١" />
            <aya index="2" text="نص اختباري ٢" />
          </sura>
          <sura index="2" name="اختبار ٢">
            <aya index="1" text="نص اختباري ٣" bismillah="سطر اختباري" />
          </sura>
        </quran>
        """;

    [Fact]
    public void Tanzil_xml_keeps_text_verbatim_with_bismillah_and_notice()
    {
        var parsed = SourceParsers.ParseTanzilXml(Utf8(FixtureXml));

        Assert.Equal("TEST FIXTURE: placeholder text, not Quran", parsed.Notice);
        Assert.Equal(3, parsed.Ayahs.Count);
        Assert.Equal(new ParsedAyah(2, 1, "نص اختباري ٣", "سطر اختباري"), parsed.Ayahs[2]);
        Assert.Null(parsed.Ayahs[0].Bismillah);
    }

    [Fact]
    public void Xml_with_a_dtd_is_rejected()
    {
        const string evil = """<?xml version="1.0"?><!DOCTYPE q [<!ENTITY x "y">]><quran><sura index="1"><aya index="1" text="&x;"/></sura></quran>""";

        Assert.Throws<XmlException>(() => SourceParsers.ParseTanzilXml(Utf8(evil)));
    }

    [Fact]
    public void Csv_reader_handles_quotes_commas_and_newlines()
    {
        var rows = SourceParsers.ReadCsv("\"a, b\",\"line1\nline2\",\"say \"\"hi\"\"\"\r\n1,2,3\n");

        Assert.Equal(["a, b", "line1\nline2", "say \"hi\""], rows[0]);
        Assert.Equal(["1", "2", "3"], rows[1]);
    }

    [Fact]
    public void QuranEnc_csv_keeps_the_information_block_and_footnotes()
    {
        const string csv = "\"Translation Info:\n# TEST FIXTURE\n# PLEASE DON'T REMOVE THIS IMPORTANT INFORMATION!\",,,,\nid,sura,aya,translation,footnotes\n1,1,1,\"Placeholder, one\",\"[1] note\"\n2,1,2,\"Placeholder two\",\"\"\n";

        var parsed = SourceParsers.ParseQuranEncCsv(Utf8(csv));

        Assert.Contains("PLEASE DON'T REMOVE", parsed.Notice, StringComparison.Ordinal);
        Assert.Equal(new ParsedTranslation(1, 1, "Placeholder, one", "[1] note"), parsed.Rows[0]);
        Assert.Null(parsed.Rows[1].Footnotes);
    }

    [Fact]
    public void Unexpected_csv_header_is_rejected()
    {
        Assert.Throws<ContentFormatException>(() => SourceParsers.ParseQuranEncCsv(Utf8("\"info\",,,,\nid,surah,verse,text\n")));
    }
}

public sealed class ImportValidatorTests
{
    private static ParsedSurahMeta Meta(int n, int count) => new(n, count, "x", "x", "x", RevelationType.Meccan, n);

    private static ParsedText Text(params (int S, int A)[] refs) =>
        new("fixture", refs.Select(r => new ParsedAyah(r.S, r.A, "placeholder", null)).ToList());

    [Fact]
    public void Consistent_partial_fixture_passes_when_completeness_is_not_required()
    {
        Assert.Empty(ImportValidator.ValidateText(Text((1, 1), (1, 2)), [Meta(1, 2)], requireComplete: false));
    }

    [Fact]
    public void Production_import_must_be_the_complete_quran()
    {
        var errors = ImportValidator.ValidateText(Text((1, 1), (1, 2)), [Meta(1, 2)], requireComplete: true);

        Assert.Contains(errors, e => e.Contains("114 surahs", StringComparison.Ordinal));
        Assert.Contains(errors, e => e.Contains("6236 ayahs", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("duplicate")]
    [InlineData("gap")]
    [InlineData("count")]
    [InlineData("surah")]
    public void Integrity_problems_are_reported(string problem)
    {
        var (text, meta) = problem switch
        {
            "duplicate" => (Text((1, 1), (1, 1)), new[] { Meta(1, 2) }),
            "gap" => (Text((1, 1), (1, 3)), new[] { Meta(1, 2) }),
            "count" => (Text((1, 1)), new[] { Meta(1, 2) }),
            _ => (Text((115, 1)), new[] { Meta(1, 1) }),
        };

        Assert.NotEmpty(ImportValidator.ValidateText(text, meta, requireComplete: false));
    }

    [Fact]
    public void Translation_must_match_the_text_references_exactly()
    {
        var textRefs = new HashSet<(int, int)> { (1, 1), (1, 2) };
        var missing = new ParsedTranslationFile("n", [new ParsedTranslation(1, 1, "t", null)]);
        var extra = new ParsedTranslationFile("n", [new ParsedTranslation(1, 1, "t", null), new ParsedTranslation(1, 2, "t", null), new ParsedTranslation(1, 3, "t", null)]);
        var ok = new ParsedTranslationFile("n", [new ParsedTranslation(1, 1, "t", null), new ParsedTranslation(1, 2, "t", null)]);

        Assert.Contains(ImportValidator.ValidateTranslation(missing, textRefs), e => e.Contains("missing", StringComparison.Ordinal));
        Assert.Contains(ImportValidator.ValidateTranslation(extra, textRefs), e => e.Contains("not in the text", StringComparison.Ordinal));
        Assert.Empty(ImportValidator.ValidateTranslation(ok, textRefs));
    }
}

/// <summary>Checks the actual approved files shipped in database/content (copied next to the test binaries).</summary>
public sealed class ApprovedContentFileTests
{
    private static string Dir(string name) => Path.Combine(QuranModule.ContentRoot, name);

    private static ParsedText TanzilText()
    {
        using var stream = File.OpenRead(Path.Combine(Dir("tanzil-quran-uthmani-1.1"), "quran-uthmani.xml"));
        return SourceParsers.ParseTanzilXml(stream);
    }

    private static IReadOnlyList<ParsedSurahMeta> TanzilMeta()
    {
        using var stream = File.OpenRead(Path.Combine(Dir("tanzil-quran-uthmani-1.1"), "quran-data.xml"));
        return SourceParsers.ParseTanzilMetadata(stream);
    }

    [Fact]
    public void Every_manifest_checksum_matches_its_file()
    {
        foreach (var path in Directory.GetFiles(QuranModule.ContentRoot, "manifest.json", SearchOption.AllDirectories))
        {
            var manifest = QuranContentImporter.LoadManifest(path);
            foreach (var file in manifest.Files.Values)
            {
                Assert.Equal(file.Sha256, QuranContentImporter.Sha256(Path.Combine(Path.GetDirectoryName(path)!, file.Path)));
            }

            Assert.Equal(ContentReviewStatus.Approved, manifest.ReviewStatus);
            Assert.False(manifest.IsFixture);
            Assert.False(string.IsNullOrWhiteSpace(manifest.Attribution));
        }
    }

    [Fact]
    public void Tanzil_text_is_complete_and_consistent_with_its_metadata()
    {
        var text = TanzilText();
        var meta = TanzilMeta();

        Assert.Empty(ImportValidator.ValidateText(text, meta, requireComplete: true));
        Assert.Equal(QuranReference.AyahCount, text.Ayahs.Count);
        Assert.Contains("CHANGING IT IS NOT ALLOWED", text.Notice, StringComparison.Ordinal);
        Assert.Contains("Tanzil Project", text.Notice, StringComparison.Ordinal);
    }

    [Fact]
    public void Parsed_text_is_byte_identical_to_the_file()
    {
        // Independent extraction with a regex over the raw file: the parser must not alter any ayah text.
        var raw = File.ReadAllText(Path.Combine(Dir("tanzil-quran-uthmani-1.1"), "quran-uthmani.xml"), Encoding.UTF8);
        var direct = Regex.Matches(raw, "<aya index=\"\\d+\"(?: bismillah=\"[^\"]*\")? text=\"([^\"]*)\"").Select(m => System.Net.WebUtility.HtmlDecode(m.Groups[1].Value)).ToList();

        Assert.Equal(direct, TanzilText().Ayahs.Select(a => a.Text).ToList());
    }

    [Theory]
    [InlineData("quranenc-english_saheeh-1.1.2", "english_saheeh_v1.1.2-csv.1.csv")]
    [InlineData("quranenc-bengali_rwwad-1.1.4", "bengali_rwwad_v1.1.4-csv.1.csv")]
    public void Translations_cover_exactly_the_text_references(string folder, string file)
    {
        using var stream = File.OpenRead(Path.Combine(Dir(folder), file));
        var translation = SourceParsers.ParseQuranEncCsv(stream);
        var refs = TanzilText().Ayahs.Select(a => (a.Surah, a.Ayah)).ToHashSet();

        Assert.Empty(ImportValidator.ValidateTranslation(translation, refs));
        Assert.Contains("PLEASE DON'T REMOVE THIS IMPORTANT INFORMATION", translation.Notice, StringComparison.Ordinal);
    }
}

public sealed class QuranDomainTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Reading_session_duration_never_decreases_and_range_must_be_ordered()
    {
        var session = new QuranReadingSession(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 12, 4), Now);

        session.Record(2, 1, 2, 10, 120, Now);
        session.Record(2, 1, 2, 12, 60, Now.AddMinutes(1)); // late retry with a smaller duration

        Assert.Equal(120, session.DurationSeconds);
        Assert.Equal(12, session.EndAyah);
        Assert.Throws<ArgumentException>(() => session.Record(2, 10, 2, 1, 10, Now));
        Assert.Throws<ArgumentOutOfRangeException>(() => session.Record(2, 1, 2, 2, QuranReadingSession.MaxDurationSeconds + 1, Now));
    }

    [Fact]
    public void Content_is_production_only_when_approved_active_and_not_a_fixture()
    {
        var description = new ContentSourceDescription(ContentType.QuranText, "k", "p", "n", "e", "1", "ar", "l", "u", "a", "s", null, null, "r",
            ContentReviewStatus.Approved, "owner", null);
        var real = new ContentVersion(description, new string('a', 64), "notice", isFixture: false, Now);
        var fixture = new ContentVersion(description, new string('a', 64), "notice", isFixture: true, Now);
        real.Activate();
        fixture.Activate();

        Assert.True(real.IsServableAsProduction);
        Assert.False(fixture.IsServableAsProduction);
    }
}
