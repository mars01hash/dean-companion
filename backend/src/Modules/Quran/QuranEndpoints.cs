using System.Globalization;
using DeenCompanion.Application.Common;
using DeenCompanion.Application.Common.Http;
using DeenCompanion.Domain.Content;
using DeenCompanion.Domain.Prayer;
using DeenCompanion.Domain.Quran;
using DeenCompanion.Domain.Users;
using DeenCompanion.Infrastructure.Persistence;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DeenCompanion.Modules.Quran;

public static class QuranEndpoints
{
    public const int MaxRangeAyahs = 300;

    public static RouteGroupBuilder MapQuranEndpoints(this RouteGroupBuilder v1)
    {
        ArgumentNullException.ThrowIfNull(v1);
        var quran = v1.MapGroup("/quran").WithTags("Quran").RequireAuthorization();

        quran.MapGet("/sources", GetSourcesAsync)
            .WithName("GetQuranSources")
            .WithSummary("Active Quran text and translation sources with licence and attribution")
            .Produces<QuranSourcesDto>();

        quran.MapGet("/surahs", GetSurahsAsync)
            .WithName("GetSurahs")
            .Produces<SurahListDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        quran.MapGet("/surahs/{number:int}", GetSurahAsync)
            .WithName("GetSurah")
            .WithSummary("A whole surah with the selected translations (?translations=en,bn)")
            .Produces<AyahRangeDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        quran.MapGet("/ayahs", GetAyahRangeAsync)
            .WithName("GetAyahRange")
            .WithSummary("Ayah range retrieval: ?surah=&from=&to=&translations= (max 300 ayahs)")
            .Produces<AyahRangeDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        quran.MapGet("/ayahs/{reference}", GetAyahAsync)
            .WithName("GetAyah")
            .WithSummary("One ayah by stable reference, e.g. /quran/ayahs/2:255")
            .Produces<AyahRangeDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        quran.MapGet("/translation", GetTranslationAsync)
            .WithName("GetTranslation")
            .WithSummary("Translation rows for a language and range: ?language=&surah=&from=&to=")
            .Produces<TranslationBlockDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        quran.MapGet("/tafsir", () => Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "No approved Tafsir source is available.",
                detail: "Tafsir is shown only from a verified, approved source (plan Phase 6). None has been approved."))
            .WithName("GetTafsir")
            .ProducesProblem(StatusCodes.Status404NotFound);

        quran.MapGet("/bookmarks", GetBookmarksAsync).WithName("GetBookmarks").Produces<IReadOnlyList<BookmarkDto>>();
        quran.MapPost("/bookmarks", CreateBookmarkAsync)
            .WithName("CreateBookmark")
            .WithSummary("Bookmark an ayah (idempotent: an existing bookmark for the same ayah is returned)")
            .WithValidation<CreateBookmarkRequest>()
            .Produces<BookmarkDto>(StatusCodes.Status201Created)
            .Produces<BookmarkDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        quran.MapDelete("/bookmarks/{id:guid}", DeleteBookmarkAsync).WithName("DeleteBookmark").Produces(StatusCodes.Status204NoContent).ProducesProblem(StatusCodes.Status404NotFound);

        quran.MapPost("/reading-sessions", UpsertReadingSessionAsync)
            .WithName("RecordReadingSession")
            .WithSummary("Create or update an app-recorded reading session (client-generated id; idempotent)")
            .WithValidation<ReadingSessionRequest>()
            .Produces<ReadingSessionDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        quran.MapGet("/reading-sessions/latest", GetLatestReadingSessionAsync)
            .WithName("GetLastReadingPosition")
            .WithSummary("The most recent reading session (last reading position); 204 if none")
            .Produces<ReadingSessionDto>()
            .Produces(StatusCodes.Status204NoContent);

        return v1;
    }

    // ---------- Content ----------

    internal static async Task<IResult> GetSourcesAsync(AppDbContext db, CancellationToken ct)
    {
        var active = await db.ContentVersions.AsNoTracking().Where(v => v.IsActive).ToListAsync(ct);
        return Results.Ok(new QuranSourcesDto(
            active.Where(v => v.ContentType == ContentType.QuranText).Select(ToDto).FirstOrDefault(),
            active.Where(v => v.ContentType == ContentType.QuranTranslation).OrderBy(v => v.Language).Select(ToDto).ToList(),
            []));
    }

    internal static async Task<IResult> GetSurahsAsync(AppDbContext db, CancellationToken ct)
    {
        var text = await ActiveTextAsync(db, ct);
        if (text is null)
        {
            return NoText();
        }

        var surahs = await db.QuranSurahs.AsNoTracking().Where(s => s.TextVersionId == text.Id).OrderBy(s => s.Number).ToListAsync(ct);
        return Results.Ok(new SurahListDto(ToDto(text), surahs.Select(ToDto).ToList()));
    }

    internal static Task<IResult> GetSurahAsync(int number, string? translations, HttpRequest request, ICurrentUser user, AppDbContext db, CancellationToken ct) =>
        RangeAsync(number, 1, int.MaxValue, translations, request, user, db, ct);

    internal static Task<IResult> GetAyahRangeAsync(int surah, int from, int to, string? translations, HttpRequest request, ICurrentUser user, AppDbContext db, CancellationToken ct)
    {
        if (to < from || to - from + 1 > MaxRangeAyahs || from < 1)
        {
            return Task.FromResult(Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["range"] = [$"'from' must be ≥ 1, 'to' ≥ 'from', and at most {MaxRangeAyahs} ayahs."],
            }));
        }

        return RangeAsync(surah, from, to, translations, request, user, db, ct);
    }

    internal static Task<IResult> GetAyahAsync(string reference, string? translations, HttpRequest request, ICurrentUser user, AppDbContext db, CancellationToken ct)
    {
        var parts = reference.Split(':');
        if (parts.Length != 2
            || !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var surah)
            || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var ayah))
        {
            return Task.FromResult(Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Use a reference like 2:255."));
        }

        return RangeAsync(surah, ayah, ayah, translations, request, user, db, ct);
    }

    private static async Task<IResult> RangeAsync(
        int surahNumber, int from, int to, string? translations, HttpRequest request, ICurrentUser user, AppDbContext db, CancellationToken ct)
    {
        var text = await ActiveTextAsync(db, ct);
        if (text is null)
        {
            return NoText();
        }

        var surah = await db.QuranSurahs.AsNoTracking().SingleOrDefaultAsync(s => s.TextVersionId == text.Id && s.Number == surahNumber, ct);
        if (surah is null || from > surah.AyahCount)
        {
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "That surah or ayah does not exist.");
        }

        var last = Math.Min(to, surah.AyahCount);
        var ayahs = await db.QuranAyahs.AsNoTracking()
            .Where(a => a.TextVersionId == text.Id && a.SurahNumber == surahNumber && a.AyahNumber >= from && a.AyahNumber <= last)
            .OrderBy(a => a.AyahNumber)
            .ToListAsync(ct);

        var languages = await TranslationLanguagesAsync(translations, request, user, db, ct);
        var versions = await db.ContentVersions.AsNoTracking()
            .Where(v => v.ContentType == ContentType.QuranTranslation && v.IsActive && languages.Contains(v.Language))
            .ToListAsync(ct);
        var versionIds = versions.Select(v => v.Id).ToList();
        var rows = await db.QuranTranslations.AsNoTracking()
            .Where(t => versionIds.Contains(t.TranslationVersionId) && t.SurahNumber == surahNumber && t.AyahNumber >= from && t.AyahNumber <= last)
            .ToListAsync(ct);

        var blocks = versions
            .OrderBy(v => languages.IndexOf(v.Language))
            .Select(v => new TranslationBlockDto(ToDto(v), rows.Where(r => r.TranslationVersionId == v.Id)
                .OrderBy(r => r.AyahNumber)
                .Select(r => new TranslationItemDto(r.SurahNumber, r.AyahNumber, r.Text, r.Footnotes)).ToList()))
            .ToList();

        return Results.Ok(new AyahRangeDto(ToDto(surah), ToDto(text),
            ayahs.Select(a => new AyahDto(a.SurahNumber, a.AyahNumber, $"{a.SurahNumber}:{a.AyahNumber}", a.Text, a.Bismillah)).ToList(),
            blocks));
    }

    internal static async Task<IResult> GetTranslationAsync(string language, int surah, int from, int to, AppDbContext db, CancellationToken ct)
    {
        var version = await db.ContentVersions.AsNoTracking()
            .SingleOrDefaultAsync(v => v.ContentType == ContentType.QuranTranslation && v.IsActive && v.Language == language, ct);
        if (version is null)
        {
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: $"No approved translation for language '{language}'.");
        }

        var rows = await db.QuranTranslations.AsNoTracking()
            .Where(t => t.TranslationVersionId == version.Id && t.SurahNumber == surah && t.AyahNumber >= from && t.AyahNumber <= to)
            .OrderBy(t => t.AyahNumber)
            .Take(MaxRangeAyahs)
            .ToListAsync(ct);
        return Results.Ok(new TranslationBlockDto(ToDto(version), rows.Select(r => new TranslationItemDto(r.SurahNumber, r.AyahNumber, r.Text, r.Footnotes)).ToList()));
    }

    /// <summary>?translations=en,bn if given; otherwise the request/preferred language (English when the UI is Arabic).</summary>
    private static async Task<List<string>> TranslationLanguagesAsync(string? translations, HttpRequest request, ICurrentUser user, AppDbContext db, CancellationToken ct)
    {
        if (translations is not null)
        {
            return translations.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(SupportedLanguages.IsSupported).Distinct().ToList();
        }

        var preference = await db.UserPreferences.AsNoTracking().Where(p => p.UserId == user.UserId).Select(p => p.Language).SingleAsync(ct);
        var language = RequestLanguage.Resolve(request, preference);
        return [language == SupportedLanguages.Arabic ? SupportedLanguages.English : language];
    }

    // ---------- Bookmarks ----------

    internal static async Task<IResult> GetBookmarksAsync(ICurrentUser user, AppDbContext db, CancellationToken ct)
    {
        var bookmarks = await db.QuranBookmarks.AsNoTracking()
            .Where(b => b.UserId == user.UserId)
            .OrderBy(b => b.SurahNumber).ThenBy(b => b.AyahNumber)
            .ToListAsync(ct);
        return Results.Ok(bookmarks.Select(ToDto).ToList());
    }

    internal static async Task<IResult> CreateBookmarkAsync(CreateBookmarkRequest request, ICurrentUser user, AppDbContext db, IClock clock, CancellationToken ct)
    {
        if (!await ReferenceExistsAsync(db, request.Surah, request.Ayah, ct))
        {
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "That ayah does not exist.");
        }

        var existing = await db.QuranBookmarks.AsNoTracking()
            .SingleOrDefaultAsync(b => b.UserId == user.UserId && b.SurahNumber == request.Surah && b.AyahNumber == request.Ayah, ct);
        if (existing is not null)
        {
            return Results.Ok(ToDto(existing));
        }

        var bookmark = new QuranBookmark(user.UserId, request.Surah, request.Ayah, request.Note, clock.UtcNow);
        db.QuranBookmarks.Add(bookmark);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            var winner = await db.QuranBookmarks.AsNoTracking()
                .SingleAsync(b => b.UserId == user.UserId && b.SurahNumber == request.Surah && b.AyahNumber == request.Ayah, ct);
            return Results.Ok(ToDto(winner));
        }

        return Results.Created($"/api/v1/quran/bookmarks/{bookmark.Id}", ToDto(bookmark));
    }

    internal static async Task<IResult> DeleteBookmarkAsync(Guid id, ICurrentUser user, AppDbContext db, CancellationToken ct)
    {
        var bookmark = await db.QuranBookmarks.SingleOrDefaultAsync(b => b.Id == id && b.UserId == user.UserId, ct);
        if (bookmark is null)
        {
            return Results.NotFound();
        }

        db.QuranBookmarks.Remove(bookmark);
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    // ---------- Reading sessions ----------

    internal static async Task<IResult> UpsertReadingSessionAsync(ReadingSessionRequest request, ICurrentUser user, AppDbContext db, IClock clock, CancellationToken ct)
    {
        var text = await ActiveTextAsync(db, ct);
        if (text is null)
        {
            return NoText();
        }

        if (!await ReferenceExistsAsync(db, request.StartSurah, request.StartAyah, ct) || !await ReferenceExistsAsync(db, request.EndSurah, request.EndAyah, ct))
        {
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "That ayah does not exist.");
        }

        var session = await db.QuranReadingSessions.SingleOrDefaultAsync(s => s.Id == request.Id, ct);
        if (session is not null && session.UserId != user.UserId)
        {
            return Results.NotFound(); // another user's id: indistinguishable from not found
        }

        var now = clock.UtcNow;
        if (session is null)
        {
            var timeZone = await db.UserPreferences.AsNoTracking().Where(p => p.UserId == user.UserId).Select(p => p.TimeZoneId).SingleAsync(ct);
            session = new QuranReadingSession(request.Id, user.UserId, text.Id, UserCalendar.Today(timeZone, now), now);
            db.QuranReadingSessions.Add(session);
        }

        session.Record(request.StartSurah, request.StartAyah, request.EndSurah, request.EndAyah, request.DurationSeconds, now);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Concurrent first write with the same client id: the other write created it; apply ours on top.
            db.ChangeTracker.Clear();
            session = await db.QuranReadingSessions.SingleAsync(s => s.Id == request.Id && s.UserId == user.UserId, ct);
            session.Record(request.StartSurah, request.StartAyah, request.EndSurah, request.EndAyah, request.DurationSeconds, now);
            await db.SaveChangesAsync(ct);
        }

        return Results.Ok(ToDto(session));
    }

    internal static async Task<IResult> GetLatestReadingSessionAsync(ICurrentUser user, AppDbContext db, CancellationToken ct)
    {
        var session = await db.QuranReadingSessions.AsNoTracking()
            .Where(s => s.UserId == user.UserId)
            .OrderByDescending(s => s.LastActivityAtUtc)
            .FirstOrDefaultAsync(ct);
        return session is null ? Results.NoContent() : Results.Ok(ToDto(session));
    }

    // ---------- Helpers ----------

    private static Task<ContentVersion?> ActiveTextAsync(AppDbContext db, CancellationToken ct) =>
        db.ContentVersions.AsNoTracking().SingleOrDefaultAsync(v => v.ContentType == ContentType.QuranText && v.IsActive, ct);

    private static async Task<bool> ReferenceExistsAsync(AppDbContext db, int surah, int ayah, CancellationToken ct)
    {
        var text = await ActiveTextAsync(db, ct);
        return text is not null && await db.QuranSurahs.AsNoTracking()
            .AnyAsync(s => s.TextVersionId == text.Id && s.Number == surah && ayah >= 1 && ayah <= s.AyahCount, ct);
    }

    private static IResult NoText() =>
        Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "No approved Quran text is available.");

    internal static ContentSourceDto ToDto(ContentVersion v) => new(
        v.Id, v.ContentType, v.SourceKey, v.SourceName, v.Provider, v.Edition, v.Version, v.Language, v.License, v.LicenseUrl,
        v.Attribution, v.SourceUrl, v.UpdatesUrl, v.SourceNotice, v.IsFixture, v.ImportedAtUtc);

    private static SurahDto ToDto(QuranSurah s) =>
        new(s.Number, s.ArabicName, s.TransliteratedName, s.EnglishName, s.AyahCount, s.RevelationType, s.RevelationOrder);

    private static BookmarkDto ToDto(QuranBookmark b) =>
        new(b.Id, b.SurahNumber, b.AyahNumber, $"{b.SurahNumber}:{b.AyahNumber}", b.Note, b.CreatedAtUtc);

    private static ReadingSessionDto ToDto(QuranReadingSession s) => new(
        s.Id, s.LocalDate, s.StartSurah, s.StartAyah, s.EndSurah, s.EndAyah, s.DurationSeconds, s.StartedAtUtc, s.LastActivityAtUtc,
        "AppRecordedReading");
}

internal sealed class CreateBookmarkRequestValidator : AbstractValidator<CreateBookmarkRequest>
{
    public CreateBookmarkRequestValidator()
    {
        RuleFor(r => r.Surah).InclusiveBetween(1, QuranReference.SurahCount);
        RuleFor(r => r.Ayah).GreaterThanOrEqualTo(1);
        RuleFor(r => r.Note).MaximumLength(QuranBookmark.NoteMaxLength);
    }
}

internal sealed class ReadingSessionRequestValidator : AbstractValidator<ReadingSessionRequest>
{
    public ReadingSessionRequestValidator()
    {
        RuleFor(r => r.Id).NotEmpty();
        RuleFor(r => r.StartSurah).InclusiveBetween(1, QuranReference.SurahCount);
        RuleFor(r => r.EndSurah).InclusiveBetween(1, QuranReference.SurahCount);
        RuleFor(r => r.StartAyah).GreaterThanOrEqualTo(1);
        RuleFor(r => r.EndAyah).GreaterThanOrEqualTo(1);
        RuleFor(r => r.DurationSeconds).InclusiveBetween(0, QuranReadingSession.MaxDurationSeconds);
        RuleFor(r => r)
            .Must(r => (r.EndSurah, r.EndAyah).CompareTo((r.StartSurah, r.StartAyah)) >= 0)
            .WithName("Range")
            .WithMessage("The end of the range must not be before its start.");
    }
}
