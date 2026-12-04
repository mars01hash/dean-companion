using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using DeenCompanion.Domain.Content;
using DeenCompanion.Domain.Quran;
using DeenCompanion.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DeenCompanion.Modules.Quran.Import;

/// <summary>A source manifest (database/content/&lt;source&gt;/manifest.json).</summary>
public sealed record ContentManifest(
    ContentType ContentType,
    string SourceKey,
    string Provider,
    string SourceName,
    string Edition,
    string Version,
    string Language,
    string License,
    string LicenseUrl,
    string Attribution,
    string SourceUrl,
    string? UpdatesUrl,
    string? DownloadUrl,
    string ReferenceScheme,
    IReadOnlyDictionary<string, ManifestFile> Files,
    ContentReviewStatus ReviewStatus,
    string? ApprovedBy,
    string? ApprovalNote,
    bool IsFixture = false)
{
    public ContentSourceDescription ToDescription() => new(
        ContentType, SourceKey, Provider, SourceName, Edition, Version, Language, License, LicenseUrl, Attribution,
        SourceUrl, UpdatesUrl, DownloadUrl, ReferenceScheme, ReviewStatus, ApprovedBy, ApprovalNote);
}

public sealed record ManifestFile(string Path, string Format, string Sha256);

public enum ImportOutcome
{
    Imported,
    AlreadyImported,
}

public sealed record ImportResult(string SourceKey, string Version, ImportOutcome Outcome, int Rows);

public sealed class ContentImportException(string message) : InvalidOperationException(message);

/// <summary>
/// Imports approved Quran text and translations verbatim from manifest-described
/// files: verifies SHA-256 checksums against the manifest, parses, validates
/// integrity, and writes everything in one transaction. Idempotent: an already
/// imported source/version with the same checksum is skipped; a changed file
/// under an unchanged version is refused (content must never change silently).
/// </summary>
public sealed class QuranContentImporter(AppDbContext db, TimeProvider time)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public static ContentManifest LoadManifest(string manifestPath) =>
        JsonSerializer.Deserialize<ContentManifest>(File.ReadAllText(manifestPath), Json)
        ?? throw new ContentImportException($"Empty manifest: {manifestPath}");

    /// <summary>Imports every manifest under <paramref name="contentRoot"/>: Quran text first, then translations.</summary>
    public async Task<IReadOnlyList<ImportResult>> ImportDirectoryAsync(string contentRoot, CancellationToken ct = default)
    {
        if (!Directory.Exists(contentRoot))
        {
            return [];
        }

        var manifests = Directory.GetFiles(contentRoot, "manifest.json", SearchOption.AllDirectories)
            .Select(path => (path, manifest: LoadManifest(path)))
            .OrderBy(m => m.manifest.ContentType)
            .ToList();

        var results = new List<ImportResult>();
        foreach (var (path, _) in manifests)
        {
            results.Add(await ImportAsync(path, ct));
        }

        return results;
    }

    public async Task<ImportResult> ImportAsync(string manifestPath, CancellationToken ct = default)
    {
        var manifest = LoadManifest(manifestPath);
        var folder = Path.GetDirectoryName(Path.GetFullPath(manifestPath))!;
        var mainKey = manifest.ContentType == ContentType.QuranText ? "text" : "translation";
        if (!manifest.Files.TryGetValue(mainKey, out var mainFile))
        {
            throw new ContentImportException($"{manifest.SourceKey}: manifest has no '{mainKey}' file.");
        }

        foreach (var (name, file) in manifest.Files)
        {
            var actual = Sha256(Path.Combine(folder, file.Path));
            if (!string.Equals(actual, file.Sha256, StringComparison.OrdinalIgnoreCase))
            {
                throw new ContentImportException($"{manifest.SourceKey}: checksum mismatch for '{name}' ({file.Path}). The file was changed.");
            }
        }

        var existing = await db.ContentVersions.AsNoTracking()
            .SingleOrDefaultAsync(v => v.SourceKey == manifest.SourceKey && v.Version == manifest.Version, ct);
        if (existing is not null)
        {
            return string.Equals(existing.Checksum, mainFile.Sha256, StringComparison.OrdinalIgnoreCase)
                ? new ImportResult(manifest.SourceKey, manifest.Version, ImportOutcome.AlreadyImported, 0)
                : throw new ContentImportException($"{manifest.SourceKey} v{manifest.Version} was already imported from a different file. Publish a new version instead.");
        }

        return manifest.ContentType switch
        {
            ContentType.QuranText => await ImportTextAsync(manifest, folder, mainFile, ct),
            ContentType.QuranTranslation => await ImportTranslationAsync(manifest, folder, mainFile, ct),
            _ => throw new ContentImportException($"{manifest.SourceKey}: content type {manifest.ContentType} is not supported by the Quran importer."),
        };
    }

    private async Task<ImportResult> ImportTextAsync(ContentManifest manifest, string folder, ManifestFile textFile, CancellationToken ct)
    {
        if (!manifest.Files.TryGetValue("metadata", out var metaFile))
        {
            throw new ContentImportException($"{manifest.SourceKey}: a Quran text needs a 'metadata' file.");
        }

        ParsedText text;
        IReadOnlyList<ParsedSurahMeta> metadata;
        await using (var stream = File.OpenRead(Path.Combine(folder, textFile.Path)))
        {
            text = SourceParsers.ParseTanzilXml(stream);
        }

        await using (var stream = File.OpenRead(Path.Combine(folder, metaFile.Path)))
        {
            metadata = SourceParsers.ParseTanzilMetadata(stream);
        }

        var errors = ImportValidator.ValidateText(text, metadata, requireComplete: !manifest.IsFixture);
        if (errors.Count > 0)
        {
            throw new ContentImportException($"{manifest.SourceKey}: {string.Join(" ", errors)}");
        }

        var present = text.Ayahs.Select(a => a.Surah).ToHashSet();
        await SaveAsync(manifest, textFile.Sha256, text.Notice, (version, ctx) =>
        {
            ctx.QuranSurahs.AddRange(metadata.Where(m => present.Contains(m.Number)).Select(m =>
                new QuranSurah(version.Id, m.Number, m.ArabicName, m.TransliteratedName, m.EnglishName, m.AyahCount, m.RevelationType, m.RevelationOrder)));
            ctx.QuranAyahs.AddRange(text.Ayahs.Select(a => new QuranAyah(version.Id, a.Surah, a.Ayah, a.Text, a.Bismillah)));
        }, ct);

        return new ImportResult(manifest.SourceKey, manifest.Version, ImportOutcome.Imported, text.Ayahs.Count);
    }

    private async Task<ImportResult> ImportTranslationAsync(ContentManifest manifest, string folder, ManifestFile file, CancellationToken ct)
    {
        var activeText = await db.ContentVersions.AsNoTracking()
            .SingleOrDefaultAsync(v => v.ContentType == ContentType.QuranText && v.IsActive, ct)
            ?? throw new ContentImportException($"{manifest.SourceKey}: import an approved Quran text before translations.");

        ParsedTranslationFile translation;
        await using (var stream = File.OpenRead(Path.Combine(folder, file.Path)))
        {
            translation = SourceParsers.ParseQuranEncCsv(stream);
        }

        var textRefs = (await db.QuranAyahs.AsNoTracking()
                .Where(a => a.TextVersionId == activeText.Id)
                .Select(a => new { a.SurahNumber, a.AyahNumber })
                .ToListAsync(ct))
            .Select(a => (a.SurahNumber, a.AyahNumber))
            .ToHashSet();
        var errors = ImportValidator.ValidateTranslation(translation, textRefs);
        if (errors.Count > 0)
        {
            throw new ContentImportException($"{manifest.SourceKey}: {string.Join(" ", errors)}");
        }

        await SaveAsync(manifest, file.Sha256, translation.Notice, (version, ctx) =>
            ctx.QuranTranslations.AddRange(translation.Rows.Select(r =>
                new QuranTranslationText(version.Id, r.Surah, r.Ayah, r.Text, r.Footnotes))), ct);

        return new ImportResult(manifest.SourceKey, manifest.Version, ImportOutcome.Imported, translation.Rows.Count);
    }

    private async Task SaveAsync(ContentManifest manifest, string checksum, string notice, Action<ContentVersion, AppDbContext> addRows, CancellationToken ct)
    {
        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async token =>
        {
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync(token);
            var version = new ContentVersion(manifest.ToDescription(), checksum.ToLowerInvariant(), notice, manifest.IsFixture, time.GetUtcNow());
            db.ContentVersions.Add(version);
            addRows(version, db);

            // Only approved content becomes active; it replaces the previous active version for the same type and language.
            if (manifest.ReviewStatus == ContentReviewStatus.Approved)
            {
                var previous = await db.ContentVersions
                    .Where(v => v.ContentType == manifest.ContentType && v.Language == manifest.Language && v.IsActive)
                    .ToListAsync(token);
                previous.ForEach(v => v.Deactivate());
                version.Activate();
            }

            await db.SaveChangesAsync(token);
            await transaction.CommitAsync(token);
            db.ChangeTracker.Clear();
        }, ct);
    }

    internal static string Sha256(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexStringLower(SHA256.HashData(stream));
    }
}
