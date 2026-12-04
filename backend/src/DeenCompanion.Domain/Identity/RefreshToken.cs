namespace DeenCompanion.Domain.Identity;

/// <summary>
/// A rotating refresh token. Only the SHA-256 hash of the token is stored.
/// All tokens issued from one sign-in share a <see cref="FamilyId"/>, which is
/// also the session id ("sid") carried in access tokens.
/// </summary>
public sealed class RefreshToken
{
    public const int TokenHashLength = 64; // hex-encoded SHA-256

    private RefreshToken()
    {
    }

    public RefreshToken(Guid userId, Guid familyId, Guid? deviceId, string tokenHash, DateTimeOffset nowUtc, DateTimeOffset expiresAtUtc)
    {
        if (tokenHash.Length != TokenHashLength)
        {
            throw new ArgumentException("Token hash must be a hex-encoded SHA-256 value.", nameof(tokenHash));
        }

        Id = Guid.NewGuid();
        UserId = userId;
        FamilyId = familyId;
        DeviceId = deviceId;
        TokenHash = tokenHash;
        CreatedAtUtc = nowUtc;
        ExpiresAtUtc = expiresAtUtc;
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public Guid FamilyId { get; private set; }

    public Guid? DeviceId { get; private set; }

    public string TokenHash { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset ExpiresAtUtc { get; private set; }

    public DateTimeOffset? RevokedAtUtc { get; private set; }

    public RefreshTokenRevocationReason? RevokedReason { get; private set; }

    public Guid? ReplacedByTokenId { get; private set; }

    public byte[] RowVersion { get; private set; } = [];

    public bool IsRevoked => RevokedAtUtc.HasValue;

    public bool IsExpired(DateTimeOffset nowUtc) => nowUtc >= ExpiresAtUtc;

    public bool IsActive(DateTimeOffset nowUtc) => !IsRevoked && !IsExpired(nowUtc);

    public void Revoke(RefreshTokenRevocationReason reason, DateTimeOffset nowUtc, Guid? replacedByTokenId = null)
    {
        if (IsRevoked)
        {
            return;
        }

        RevokedAtUtc = nowUtc;
        RevokedReason = reason;
        ReplacedByTokenId = replacedByTokenId;
    }
}

public enum RefreshTokenRevocationReason
{
    Rotated = 0,
    Logout = 1,
    ReuseDetected = 2,
}
