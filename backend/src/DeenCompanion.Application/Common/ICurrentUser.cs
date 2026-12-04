namespace DeenCompanion.Application.Common;

/// <summary>
/// The authenticated caller, derived from the validated access token.
/// User-owned data must always be scoped with <see cref="UserId"/>; client-supplied
/// user ids are never trusted.
/// </summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }

    /// <summary>Authenticated user id. Throws if the request is not authenticated.</summary>
    Guid UserId { get; }

    /// <summary>Session (refresh-token family) id of the current access token, if any.</summary>
    Guid? SessionId { get; }
}
