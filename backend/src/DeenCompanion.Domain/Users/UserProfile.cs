namespace DeenCompanion.Domain.Users;

/// <summary>Personal profile, one per user (1:1 with the identity user).</summary>
public sealed class UserProfile
{
    public const int DisplayNameMaxLength = 100;

    private UserProfile()
    {
    }

    public UserProfile(Guid userId, string? displayName, DateTimeOffset nowUtc)
    {
        UserId = userId;
        DisplayName = displayName;
        CreatedAtUtc = nowUtc;
        UpdatedAtUtc = nowUtc;
    }

    public Guid UserId { get; private set; }

    public string? DisplayName { get; private set; }

    public LearningLevel? LearningLevel { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset UpdatedAtUtc { get; private set; }

    /// <summary>When the user finished onboarding; null until then.</summary>
    public DateTimeOffset? OnboardingCompletedAtUtc { get; private set; }

    /// <summary>Marks onboarding complete. The first completion time is kept.</summary>
    public void CompleteOnboarding(DateTimeOffset nowUtc)
    {
        OnboardingCompletedAtUtc ??= nowUtc;
        UpdatedAtUtc = nowUtc;
    }

    /// <summary>Optimistic concurrency token (SQL Server rowversion).</summary>
    public byte[] RowVersion { get; private set; } = [];

    public void Update(string? displayName, LearningLevel? learningLevel, DateTimeOffset nowUtc)
    {
        DisplayName = string.IsNullOrWhiteSpace(displayName) ? null : displayName.Trim();
        LearningLevel = learningLevel;
        UpdatedAtUtc = nowUtc;
    }
}
