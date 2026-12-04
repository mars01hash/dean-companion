using System.Net;
using System.Net.Http.Json;
using DeenCompanion.Domain.Content;
using DeenCompanion.Domain.Prayer;
using DeenCompanion.IntegrationTests.Infrastructure;
using DeenCompanion.Infrastructure.Persistence;
using DeenCompanion.Modules.Quran;
using DeenCompanion.Modules.Quran.Import;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DeenCompanion.IntegrationTests;

[Collection(ApiTestGroup.Name)]
public sealed class QuranTests(ApiFactory factory)
{
    private readonly ApiClient _api = new(factory.CreateClient());

    private async Task<string> TokenAsync(string language = "en") => (await _api.RegisterAsync(language: language)).Auth.AccessToken;

    private async Task<T> GetAsync<T>(string path, string token)
    {
        using var response = await _api.SendAsync(HttpMethod.Get, path, token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<T>(ApiClient.Json))!;
    }

    private static ParsedText FileText()
    {
        using var stream = File.OpenRead(Path.Combine(QuranModule.ContentRoot, "tanzil-quran-uthmani-1.1", "quran-uthmani.xml"));
        return SourceParsers.ParseTanzilXml(stream);
    }

    [Fact]
    public async Task Approved_sources_are_imported_active_and_attributed()
    {
        var token = await TokenAsync();

        var sources = await GetAsync<QuranSourcesDto>("/api/v1/quran/sources", token);

        Assert.NotNull(sources.Text);
        Assert.Equal("tanzil.quran-uthmani", sources.Text.SourceKey);
        Assert.Equal("1.1", sources.Text.Version);
        Assert.False(sources.Text.IsFixture);
        Assert.Contains("Tanzil", sources.Text.Attribution, StringComparison.Ordinal);
        Assert.Contains("CHANGING IT IS NOT ALLOWED", sources.Text.Notice, StringComparison.Ordinal);
        Assert.Equal(["bn", "en"], sources.Translations.Select(t => t.Language));
        Assert.Contains(sources.Translations, t => t.SourceKey == "quranenc.english_saheeh" && t.Version == "1.1.2");
        Assert.Contains(sources.Translations, t => t.SourceKey == "quranenc.bengali_rwwad" && t.Version == "1.1.4");
        Assert.All(sources.Translations, t => Assert.Contains("PLEASE DON'T REMOVE", t.Notice, StringComparison.Ordinal));
        Assert.Empty(sources.Tafsir);
    }

    [Fact]
    public async Task Surah_list_has_114_surahs_and_6236_ayahs()
    {
        var token = await TokenAsync();

        var list = await GetAsync<SurahListDto>("/api/v1/quran/surahs", token);

        Assert.Equal(114, list.Surahs.Count);
        Assert.Equal(Enumerable.Range(1, 114), list.Surahs.Select(s => s.Number));
        Assert.Equal(6236, list.Surahs.Sum(s => s.AyahCount));
        Assert.Equal(7, list.Surahs[0].AyahCount);
    }

    [Fact]
    public async Task Served_arabic_text_is_identical_to_the_source_file()
    {
        var token = await TokenAsync();
        var file = FileText().Ayahs;

        var fatiha = await GetAsync<AyahRangeDto>("/api/v1/quran/surahs/1", token);
        var ikhlas = await GetAsync<AyahRangeDto>("/api/v1/quran/surahs/112", token);
        var all = await factory.WithDbAsync(db => db.QuranAyahs.AsNoTracking().CountAsync());

        Assert.Equal(file.Where(a => a.Surah == 1).Select(a => a.Text), fatiha.Ayahs.Select(a => a.Text));
        Assert.Equal(file.Where(a => a.Surah == 112).Select(a => a.Text), ikhlas.Ayahs.Select(a => a.Text));
        Assert.Equal(file.Single(a => a.Surah == 112 && a.Ayah == 1).Bismillah, ikhlas.Ayahs[0].Bismillah);
        Assert.Equal("112:1", ikhlas.Ayahs[0].Reference);
        Assert.True(all >= 6236);
    }

    [Fact]
    public async Task Translations_are_returned_with_attribution_per_requested_language()
    {
        var token = await TokenAsync();

        var range = await GetAsync<AyahRangeDto>("/api/v1/quran/surahs/1?translations=bn,en", token);

        Assert.Equal(7, range.Ayahs.Count);
        Assert.Equal(["bn", "en"], range.Translations.Select(t => t.Source.Language));
        Assert.All(range.Translations, block =>
        {
            Assert.Equal(Enumerable.Range(1, 7), block.Items.Select(i => i.Ayah));
            Assert.False(string.IsNullOrWhiteSpace(block.Source.Attribution));
        });
    }

    [Fact]
    public async Task Default_translation_follows_the_users_language()
    {
        var bangla = await GetAsync<AyahRangeDto>("/api/v1/quran/surahs/1", await TokenAsync("bn"));
        var arabicUi = await GetAsync<AyahRangeDto>("/api/v1/quran/surahs/1", await TokenAsync("ar"));

        Assert.Equal("bn", Assert.Single(bangla.Translations).Source.Language);
        Assert.Equal("en", Assert.Single(arabicUi.Translations).Source.Language); // Arabic UI: English translation alongside the Arabic text
    }

    [Fact]
    public async Task Surah_and_ayah_boundaries_are_enforced()
    {
        var token = await TokenAsync();

        var ayatKursiArea = await GetAsync<AyahRangeDto>("/api/v1/quran/ayahs/2:286?translations=en", token);
        using var pastEnd = await _api.SendAsync(HttpMethod.Get, "/api/v1/quran/ayahs/2:287", token);
        using var surah115 = await _api.SendAsync(HttpMethod.Get, "/api/v1/quran/surahs/115", token);
        using var surah0 = await _api.SendAsync(HttpMethod.Get, "/api/v1/quran/surahs/0", token);
        using var badRef = await _api.SendAsync(HttpMethod.Get, "/api/v1/quran/ayahs/abc", token);
        using var tooLong = await _api.SendAsync(HttpMethod.Get, "/api/v1/quran/ayahs?surah=2&from=1&to=301", token);
        var clipped = await GetAsync<AyahRangeDto>("/api/v1/quran/ayahs?surah=1&from=5&to=20", token);

        Assert.Equal("2:286", Assert.Single(ayatKursiArea.Ayahs).Reference);
        Assert.Equal(HttpStatusCode.NotFound, pastEnd.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, surah115.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, surah0.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, badRef.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
        Assert.Equal([5, 6, 7], clipped.Ayahs.Select(a => a.Ayah));
    }

    [Fact]
    public async Task Tafsir_is_not_served_without_an_approved_source()
    {
        using var response = await _api.SendAsync(HttpMethod.Get, "/api/v1/quran/tafsir", await TokenAsync());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Bookmarks_persist_are_idempotent_and_private()
    {
        var a = await TokenAsync();
        var b = await TokenAsync();

        using var create = await _api.SendAsync(HttpMethod.Post, "/api/v1/quran/bookmarks", a, new { surah = 2, ayah = 255, note = "Revise" });
        var created = (await create.Content.ReadFromJsonAsync<BookmarkDto>(ApiClient.Json))!;
        using var again = await _api.SendAsync(HttpMethod.Post, "/api/v1/quran/bookmarks", a, new { surah = 2, ayah = 255 });
        var repeated = (await again.Content.ReadFromJsonAsync<BookmarkDto>(ApiClient.Json))!;
        using var invalid = await _api.SendAsync(HttpMethod.Post, "/api/v1/quran/bookmarks", a, new { surah = 1, ayah = 8 });
        using var bDeletes = await _api.SendAsync(HttpMethod.Delete, $"/api/v1/quran/bookmarks/{created.Id}", b);
        var listA = await GetAsync<List<BookmarkDto>>("/api/v1/quran/bookmarks", a);
        var listB = await GetAsync<List<BookmarkDto>>("/api/v1/quran/bookmarks", b);
        using var delete = await _api.SendAsync(HttpMethod.Delete, $"/api/v1/quran/bookmarks/{created.Id}", a);
        var afterDelete = await GetAsync<List<BookmarkDto>>("/api/v1/quran/bookmarks", a);

        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
        Assert.Equal(created.Id, repeated.Id);
        Assert.Equal("Revise", created.Note);
        Assert.Equal(HttpStatusCode.NotFound, invalid.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, bDeletes.StatusCode);
        Assert.Equal("2:255", Assert.Single(listA).Reference);
        Assert.Empty(listB);
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Empty(afterDelete);
    }

    [Fact]
    public async Task Reading_sessions_are_recorded_idempotently_and_give_the_last_position()
    {
        var token = await TokenAsync();
        var id = Guid.NewGuid();

        using var first = await _api.SendAsync(HttpMethod.Post, "/api/v1/quran/reading-sessions", token,
            new { id, startSurah = 2, startAyah = 1, endSurah = 2, endAyah = 5, durationSeconds = 60 });
        using var update = await _api.SendAsync(HttpMethod.Post, "/api/v1/quran/reading-sessions", token,
            new { id, startSurah = 2, startAyah = 1, endSurah = 2, endAyah = 20, durationSeconds = 240 });
        using var retryOld = await _api.SendAsync(HttpMethod.Post, "/api/v1/quran/reading-sessions", token,
            new { id, startSurah = 2, startAyah = 1, endSurah = 2, endAyah = 20, durationSeconds = 60 });
        var latest = await GetAsync<ReadingSessionDto>("/api/v1/quran/reading-sessions/latest", token);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(id, latest.Id);
        Assert.Equal(20, latest.EndAyah);
        Assert.Equal(240, latest.DurationSeconds); // a late retry never shortens the session
        Assert.Equal("AppRecordedReading", latest.Kind);
        Assert.Equal(UserCalendar.Today("Asia/Dhaka", DateTimeOffset.UtcNow), latest.LocalDate);
        Assert.Equal(1, await factory.WithDbAsync(db => db.QuranReadingSessions.CountAsync(s => s.Id == id)));
    }

    [Fact]
    public async Task Reading_sessions_validate_ranges_and_ownership()
    {
        var a = await TokenAsync();
        var b = await TokenAsync();
        var id = Guid.NewGuid();
        using var created = await _api.SendAsync(HttpMethod.Post, "/api/v1/quran/reading-sessions", a,
            new { id, startSurah = 1, startAyah = 1, endSurah = 1, endAyah = 7, durationSeconds = 30 });

        using var hijack = await _api.SendAsync(HttpMethod.Post, "/api/v1/quran/reading-sessions", b,
            new { id, startSurah = 1, startAyah = 1, endSurah = 1, endAyah = 7, durationSeconds = 999 });
        using var backwards = await _api.SendAsync(HttpMethod.Post, "/api/v1/quran/reading-sessions", a,
            new { id = Guid.NewGuid(), startSurah = 2, startAyah = 10, endSurah = 2, endAyah = 1, durationSeconds = 5 });
        using var beyond = await _api.SendAsync(HttpMethod.Post, "/api/v1/quran/reading-sessions", a,
            new { id = Guid.NewGuid(), startSurah = 1, startAyah = 1, endSurah = 1, endAyah = 8, durationSeconds = 5 });
        using var none = await _api.SendAsync(HttpMethod.Get, "/api/v1/quran/reading-sessions/latest", b);

        Assert.Equal(HttpStatusCode.NotFound, hijack.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, backwards.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, beyond.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, none.StatusCode);
        Assert.Equal(30, (await GetAsync<ReadingSessionDto>("/api/v1/quran/reading-sessions/latest", a)).DurationSeconds);
    }

    [Fact]
    public async Task Import_is_idempotent_and_refuses_changed_files()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var importer = scope.ServiceProvider.GetRequiredService<QuranContentImporter>();

        var again = await importer.ImportDirectoryAsync(QuranModule.ContentRoot);
        Assert.All(again, r => Assert.Equal(ImportOutcome.AlreadyImported, r.Outcome));

        // Copy the English translation, alter one character, and try to import it under the same manifest.
        var temp = Directory.CreateTempSubdirectory("dc-tamper-");
        try
        {
            var source = Path.Combine(QuranModule.ContentRoot, "quranenc-english_saheeh-1.1.2");
            foreach (var f in Directory.GetFiles(source))
            {
                File.Copy(f, Path.Combine(temp.FullName, Path.GetFileName(f)));
            }

            var csv = Path.Combine(temp.FullName, "english_saheeh_v1.1.2-csv.1.csv");
            await File.WriteAllTextAsync(csv, (await File.ReadAllTextAsync(csv)).Replace("Merciful", "Mercyful", StringComparison.Ordinal));

            var error = await Assert.ThrowsAsync<ContentImportException>(() => importer.ImportAsync(Path.Combine(temp.FullName, "manifest.json")));
            Assert.Contains("checksum mismatch", error.Message, StringComparison.Ordinal);
        }
        finally
        {
            temp.Delete(recursive: true);
        }

        var versions = await factory.WithDbAsync(db => db.ContentVersions.AsNoTracking().Where(v => v.IsActive).ToListAsync());
        Assert.Equal(3, versions.Count);
        Assert.All(versions, v => Assert.Equal(ContentReviewStatus.Approved, v.ReviewStatus));
    }

    [Fact]
    public async Task Quran_endpoints_require_authentication()
    {
        using var response = await _api.SendAsync(HttpMethod.Get, "/api/v1/quran/surahs", null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
