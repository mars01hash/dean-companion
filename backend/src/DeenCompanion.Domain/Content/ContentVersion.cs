namespace DeenCompanion.Domain.Content;

public enum ContentType
{
    QuranText = 1,
    QuranTranslation = 2,
    QuranTafsir = 3,
    Hadith = 4,
    Zikr = 5,
}

public enum ContentReviewStatus
{
    Draft = 0,
    Reviewed = 1,
    Approved = 2,
    Retired = 3,
}

/// <summary>
/// One imported edition of a content source (the source register row from
/// plan §9). Every Quran ayah and translation row points to its version, so
/// any text shown in the app is traceable to provider, edition, licence,
/// file checksum and import time. Content is stored verbatim and never edited:
/// a correction is a new version.
/// </summary>
public sealed class ContentVersion
{
    public const int ShortMaxLength = 200;
    public const int LongMaxLength = 1000;

    private ContentVersion()
    {
    }

    public ContentVersion(ContentSourceDescription source, string checksum, string sourceNotice, bool isFixture, DateTimeOffset nowUtc)
    {
        ArgumentNullException.ThrowIfNull(source);
        Id = Guid.NewGuid();
        ContentType = source.ContentType;
        SourceKey = source.SourceKey;
        Provider = source.Provider;
        SourceName = source.SourceName;
        Edition = source.Edition;
        Version = source.Version;
        Language = source.Language;
        License = source.License;
        LicenseUrl = source.LicenseUrl;
        Attribution = source.Attribution;
        SourceUrl = source.SourceUrl;
        UpdatesUrl = source.UpdatesUrl;
        DownloadUrl = source.DownloadUrl;
        ReferenceScheme = source.ReferenceScheme;
        ReviewStatus = source.ReviewStatus;
        ApprovedBy = source.ApprovedBy;
        ApprovalNote = source.ApprovalNote;
        Checksum = checksum;
        SourceNotice = sourceNotice;
        IsFixture = isFixture;
        ImportedAtUtc = nowUtc;
    }

    public Guid Id { get; private set; }

    public ContentType ContentType { get; private set; }

    /// <summary>Stable source identifier, e.g. "tanzil.quran-uthmani" or "quranenc.english_saheeh".</summary>
    public string SourceKey { get; private set; } = string.Empty;

    public string Provider { get; private set; } = string.Empty;

    public string SourceName { get; private set; } = string.Empty;

    public string Edition { get; private set; } = string.Empty;

    /// <summary>Publisher's version, e.g. "1.1" or "1.1.2".</summary>
    public string Version { get; private set; } = string.Empty;

    public string Language { get; private set; } = string.Empty;

    public string License { get; private set; } = string.Empty;

    public string LicenseUrl { get; private set; } = string.Empty;

    /// <summary>Attribution text the app must display wherever the content is shown.</summary>
    public string Attribution { get; private set; } = string.Empty;

    public string SourceUrl { get; private set; } = string.Empty;

    public string? UpdatesUrl { get; private set; }

    public string? DownloadUrl { get; private set; }

    public string ReferenceScheme { get; private set; } = string.Empty;

    /// <summary>SHA-256 of the imported file(s), verified against the manifest before import.</summary>
    public string Checksum { get; private set; } = string.Empty;

    /// <summary>The publisher's copyright/information block, kept verbatim as required.</summary>
    public string SourceNotice { get; private set; } = string.Empty;

    public ContentReviewStatus ReviewStatus { get; private set; }

    public string? ApprovedBy { get; private set; }

    public string? ApprovalNote { get; private set; }

    /// <summary>Test fixtures are never presented as production religious content.</summary>
    public bool IsFixture { get; private set; }

    /// <summary>The version currently served for its content type and language.</summary>
    public bool IsActive { get; private set; }

    public DateTimeOffset ImportedAtUtc { get; private set; }

    /// <summary>Production content: approved, real (not a fixture) and active.</summary>
    public bool IsServableAsProduction => IsActive && !IsFixture && ReviewStatus == ContentReviewStatus.Approved;

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;
}

/// <summary>Source description from an import manifest.</summary>
public sealed record ContentSourceDescription(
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
    ContentReviewStatus ReviewStatus,
    string? ApprovedBy,
    string? ApprovalNote);
