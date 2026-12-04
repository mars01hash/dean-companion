namespace DeenCompanion.Domain.Prayer;

/// <summary>
/// The user's own record of one prayer on one local calendar day. Always
/// self-reported: the app cannot observe prayer (plan §2.4). One row per
/// user, date and prayer (unique).
/// </summary>
public sealed class PrayerLog
{
    private PrayerLog()
    {
    }

    public PrayerLog(Guid userId, DateOnly localDate, DailyPrayer prayer, PrayerStatus status, DateTimeOffset nowUtc)
    {
        if (!Enum.IsDefined(prayer))
        {
            throw new ArgumentOutOfRangeException(nameof(prayer));
        }

        Id = Guid.NewGuid();
        UserId = userId;
        LocalDate = localDate;
        Prayer = prayer;
        Source = PrayerLogSource.SelfReported;
        CreatedAtUtc = nowUtc;
        SetStatus(status, nowUtc);
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    /// <summary>Calendar day in the user's time zone.</summary>
    public DateOnly LocalDate { get; private set; }

    public DailyPrayer Prayer { get; private set; }

    public PrayerStatus Status { get; private set; }

    public PrayerLogSource Source { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset UpdatedAtUtc { get; private set; }

    public byte[] RowVersion { get; private set; } = [];

    public void SetStatus(PrayerStatus status, DateTimeOffset nowUtc)
    {
        if (!Enum.IsDefined(status))
        {
            throw new ArgumentOutOfRangeException(nameof(status));
        }

        Status = status;
        UpdatedAtUtc = nowUtc;
    }
}
