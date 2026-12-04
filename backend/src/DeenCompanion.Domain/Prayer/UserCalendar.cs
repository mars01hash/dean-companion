namespace DeenCompanion.Domain.Prayer;

/// <summary>
/// Calendar-day logic in the user's own time zone. Event timestamps are stored
/// in UTC; the business date (which day a prayer belongs to) is the user's
/// local date (plan §6 database rules).
/// </summary>
public static class UserCalendar
{
    /// <summary>The user's current local date, e.g. 2026-12-05 in Dhaka at 2026-12-04T19:30Z.</summary>
    public static DateOnly Today(string timeZoneId, DateTimeOffset utcNow)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(utcNow, zone).DateTime);
    }

    /// <summary>The local date of a UTC instant in the given time zone.</summary>
    public static DateOnly LocalDateOf(DateTimeOffset utcInstant, string timeZoneId) => Today(timeZoneId, utcInstant);
}
