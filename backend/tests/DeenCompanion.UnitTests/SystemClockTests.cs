using DeenCompanion.Infrastructure.Time;

namespace DeenCompanion.UnitTests;

public sealed class SystemClockTests
{
    [Fact]
    public void UtcNow_comes_from_time_provider_and_is_utc()
    {
        var fixedTime = new DateTimeOffset(2026, 12, 4, 18, 0, 0, TimeSpan.Zero);
        var clock = new SystemClock(new FixedTimeProvider(fixedTime));

        Assert.Equal(fixedTime, clock.UtcNow);
        Assert.Equal(TimeSpan.Zero, clock.UtcNow.Offset);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
