using DeenCompanion.Application.Common;
using DeenCompanion.Modules.Identity.Tokens;
using Microsoft.AspNetCore.Http;

namespace DeenCompanion.Modules.Identity;

/// <summary><see cref="ICurrentUser"/> backed by the validated JWT on the current request.</summary>
internal sealed class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public bool IsAuthenticated => httpContextAccessor.HttpContext?.User.Identity?.IsAuthenticated == true;

    public Guid UserId =>
        TryGetGuid(AuthClaimTypes.Subject)
        ?? throw new InvalidOperationException("No authenticated user on this request.");

    public Guid? SessionId => TryGetGuid(AuthClaimTypes.SessionId);

    private Guid? TryGetGuid(string claimType)
    {
        var value = httpContextAccessor.HttpContext?.User.FindFirst(claimType)?.Value;
        return Guid.TryParse(value, out var id) ? id : null;
    }
}
