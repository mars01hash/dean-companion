using DeenCompanion.Domain.Identity;
using DeenCompanion.Modules.Identity;
using DeenCompanion.Modules.Identity.Tokens;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;

namespace DeenCompanion.UnitTests;

public sealed class RefreshTokenSecretTests
{
    [Fact]
    public void Creates_unique_tokens_with_matching_sha256_hex_hash()
    {
        var (token1, hash1) = RefreshTokenSecret.Create();
        var (token2, hash2) = RefreshTokenSecret.Create();

        Assert.NotEqual(token1, token2);
        Assert.NotEqual(hash1, hash2);
        Assert.Equal(64, hash1.Length);
        Assert.Matches("^[0-9a-f]{64}$", hash1);
        Assert.Equal(hash1, RefreshTokenSecret.Hash(token1));
        Assert.DoesNotContain(token1, hash1, StringComparison.Ordinal);
        Assert.True(token1.Length >= 43); // 256 bits base64url
    }
}

public sealed class AccessTokenIssuerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Issues_short_lived_token_with_only_opaque_identifiers()
    {
        var options = Options.Create(new JwtOptions
        {
            Issuer = "issuer",
            Audience = "audience",
            SigningKey = "unit-test-signing-key-0123456789-abcdefghijklmnopq",
            AccessTokenMinutes = 15,
        });
        var issuer = new AccessTokenIssuer(options, new FixedTimeProvider(Now));
        var userId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();

        var issued = issuer.Issue(userId, sessionId);

        Assert.Equal(Now.AddMinutes(15), issued.ExpiresAtUtc);
        var jwt = new JsonWebToken(issued.Token);
        Assert.Equal("HS256", jwt.Alg);
        Assert.Equal(userId.ToString(), jwt.Subject);
        Assert.Equal(sessionId.ToString(), jwt.GetClaim(JwtRegisteredClaimNames.Sid).Value);
        Assert.Equal("issuer", jwt.Issuer);
        Assert.Contains("audience", jwt.Audiences);
        Assert.DoesNotContain(jwt.Claims, c => c.Type is "email" or JwtRegisteredClaimNames.Email or "name");
    }

    [Theory]
    [InlineData("", false)]
    [InlineData("REPLACE_WITH_SECRET", false)]
    [InlineData("too-short-key", false)]
    [InlineData("a-sufficiently-long-signing-key-of-32-bytes!", true)]
    public void Signing_key_must_be_at_least_256_bits(string key, bool valid)
    {
        Assert.Equal(valid, new JwtOptions { SigningKey = key }.HasValidSigningKey());
    }
}

public sealed class RefreshTokenDomainTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Token_is_active_until_revoked_or_expired()
    {
        var token = new RefreshToken(Guid.NewGuid(), Guid.NewGuid(), null, new string('a', 64), Now, Now.AddDays(30));

        Assert.True(token.IsActive(Now));
        Assert.False(token.IsActive(Now.AddDays(30)));

        token.Revoke(RefreshTokenRevocationReason.Logout, Now.AddMinutes(1));
        Assert.False(token.IsActive(Now.AddMinutes(2)));
        Assert.Equal(RefreshTokenRevocationReason.Logout, token.RevokedReason);
    }

    [Fact]
    public void Revoke_is_idempotent_and_keeps_first_reason()
    {
        var token = new RefreshToken(Guid.NewGuid(), Guid.NewGuid(), null, new string('b', 64), Now, Now.AddDays(1));

        token.Revoke(RefreshTokenRevocationReason.Rotated, Now, Guid.NewGuid());
        token.Revoke(RefreshTokenRevocationReason.ReuseDetected, Now.AddMinutes(5));

        Assert.Equal(RefreshTokenRevocationReason.Rotated, token.RevokedReason);
        Assert.Equal(Now, token.RevokedAtUtc);
    }

    [Fact]
    public void Rejects_values_that_are_not_sha256_hex()
    {
        Assert.Throws<ArgumentException>(() =>
            new RefreshToken(Guid.NewGuid(), Guid.NewGuid(), null, "plain-token", Now, Now.AddDays(1)));
    }
}

internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}
