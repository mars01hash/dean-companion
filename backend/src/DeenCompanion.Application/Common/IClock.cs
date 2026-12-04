namespace DeenCompanion.Application.Common;

/// <summary>
/// Abstraction over the system clock so time-dependent rules (prayer days,
/// daily task generation) can be tested deterministically.
/// Always returns UTC.
/// </summary>
public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
