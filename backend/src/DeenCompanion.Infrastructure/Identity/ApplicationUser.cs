using Microsoft.AspNetCore.Identity;

namespace DeenCompanion.Infrastructure.Identity;

/// <summary>ASP.NET Core Identity user (table identity.Users). Password is stored only as a hash.</summary>
public sealed class ApplicationUser : IdentityUser<Guid>
{
    public DateTimeOffset CreatedAtUtc { get; set; }
}
