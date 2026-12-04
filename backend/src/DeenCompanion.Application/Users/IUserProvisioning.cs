namespace DeenCompanion.Application.Users;

/// <summary>
/// Creates the per-user records owned by other modules (profile, preferences)
/// when an account is registered. Implemented by the UserProfile module and
/// called by the Identity module inside the registration transaction, so the
/// two modules do not reference each other.
/// </summary>
public interface IUserProvisioning
{
    /// <summary>Adds the new user's records to the unit of work. The caller saves.</summary>
    void Provision(Guid userId, string? displayName, string? language, DateTimeOffset nowUtc);
}
