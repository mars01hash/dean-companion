using DeenCompanion.Application.Users;
using DeenCompanion.Domain.Users;
using DeenCompanion.Infrastructure.Persistence;

namespace DeenCompanion.Modules.UserProfile;

/// <summary>Creates the default profile and preferences for a newly registered user.</summary>
internal sealed class UserProvisioning(AppDbContext db) : IUserProvisioning
{
    public void Provision(Guid userId, string? displayName, string? language, DateTimeOffset nowUtc)
    {
        var name = string.IsNullOrWhiteSpace(displayName) ? null : displayName.Trim();
        db.UserProfiles.Add(new Domain.Users.UserProfile(userId, name, nowUtc));
        db.UserPreferences.Add(new UserPreferences(userId, language ?? SupportedLanguages.English, nowUtc));
    }
}
