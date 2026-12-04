using System.Security.Cryptography;
using System.Text;

namespace DeenCompanion.Domain.Tasks;

/// <summary>
/// Chooses a user's tasks for one day from approved templates. Deterministic:
/// the same user, date and template set always give the same result, which
/// makes generation idempotent and safe under concurrent requests.
/// </summary>
public static class TaskSelector
{
    /// <summary>
    /// After this many consecutive days with tasks but none completed, the
    /// next day is a "gentle restart": one short, easy task (D-049).
    /// </summary>
    public const int GentleRestartAfterDays = 3;

    public sealed record Selection(IReadOnlyList<TaskTemplate> Templates, bool GentleRestart);

    public static Selection Select(
        IEnumerable<TaskTemplate> templates,
        Guid userId,
        DateOnly date,
        int dailyLimit,
        int preferredDurationMinutes,
        IReadOnlySet<Guid> yesterdayTemplateIds,
        bool gentleRestart)
    {
        ArgumentNullException.ThrowIfNull(templates);
        ArgumentNullException.ThrowIfNull(yesterdayTemplateIds);

        // Only approved templates can ever be assigned (Draft religious content never is).
        var eligible = templates.Where(t => t.IsAssignable).ToList();
        if (eligible.Count == 0 || dailyLimit < 1)
        {
            return new Selection([], gentleRestart);
        }

        if (gentleRestart)
        {
            var easy = eligible.Where(t => t.Difficulty == TaskDifficulty.Easy).ToList();
            var single = (easy.Count > 0 ? easy : eligible)
                .OrderBy(t => t.DurationMinutes)
                .ThenBy(t => Rank(userId, date, t.Key))
                .Take(1)
                .ToList();
            return new Selection(single, true);
        }

        // Respect the preferred task length; if nothing fits, use the shortest available.
        var fitting = eligible.Where(t => t.DurationMinutes <= preferredDurationMinutes).ToList();
        if (fitting.Count == 0)
        {
            var shortest = eligible.Min(t => t.DurationMinutes);
            fitting = eligible.Where(t => t.DurationMinutes == shortest).ToList();
        }

        // Stable pseudo-random order; yesterday's templates go last for variety.
        var ordered = fitting
            .OrderBy(t => yesterdayTemplateIds.Contains(t.Id))
            .ThenBy(t => Rank(userId, date, t.Key))
            .ToList();

        // Prefer one task per category before repeating a category.
        var picked = new List<TaskTemplate>();
        var categories = new HashSet<TaskCategory>();
        foreach (var template in ordered)
        {
            if (picked.Count == dailyLimit)
            {
                break;
            }

            if (categories.Add(template.Category))
            {
                picked.Add(template);
            }
        }

        foreach (var template in ordered)
        {
            if (picked.Count == dailyLimit)
            {
                break;
            }

            if (!picked.Contains(template))
            {
                picked.Add(template);
            }
        }

        return new Selection(picked, false);
    }

    /// <summary>Stable across processes and machines (string.GetHashCode is not).</summary>
    internal static ulong Rank(Guid userId, DateOnly date, string key)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes($"{userId:N}|{date:yyyy-MM-dd}|{key}"));
        return BitConverter.ToUInt64(bytes, 0);
    }
}
