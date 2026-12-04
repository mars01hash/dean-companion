using DeenCompanion.Application.Common;
using DeenCompanion.Application.Common.Http;
using DeenCompanion.Infrastructure.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DeenCompanion.Modules.UserProfile;

public static class UserProfileEndpoints
{
    public static RouteGroupBuilder MapUserProfileEndpoints(this RouteGroupBuilder v1)
    {
        ArgumentNullException.ThrowIfNull(v1);

        // Every route acts on the authenticated user only ("me"); there is no
        // route that accepts another user's id.
        var me = v1.MapGroup("/users/me").WithTags("Users").RequireAuthorization();

        me.MapGet(string.Empty, GetMeAsync)
            .WithName("GetCurrentUser")
            .WithSummary("Current user's account, profile and preferences")
            .Produces<MeResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        me.MapPut("/profile", UpdateProfileAsync)
            .WithName("UpdateProfile")
            .WithSummary("Update the current user's profile")
            .WithValidation<UpdateProfileRequest>()
            .Produces<MeResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        me.MapPut("/preferences", UpdatePreferencesAsync)
            .WithName("UpdatePreferences")
            .WithSummary("Replace the current user's preferences")
            .WithValidation<UpdatePreferencesRequest>()
            .Produces<MeResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        me.MapPut("/onboarding", CompleteOnboardingAsync)
            .WithName("CompleteOnboarding")
            .WithSummary("Save onboarding answers and mark onboarding complete (idempotent)")
            .WithValidation<CompleteOnboardingRequest>()
            .Produces<MeResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        return v1;
    }

    internal static async Task<IResult> GetMeAsync(ICurrentUser currentUser, AppDbContext db, CancellationToken ct)
    {
        var me = await LoadMeAsync(db, currentUser.UserId, ct);
        return me is null ? Results.NotFound() : Results.Ok(me);
    }

    internal static async Task<IResult> UpdateProfileAsync(
        UpdateProfileRequest request, ICurrentUser currentUser, AppDbContext db, IClock clock, CancellationToken ct)
    {
        var userId = currentUser.UserId;
        var profile = await db.UserProfiles.SingleOrDefaultAsync(p => p.UserId == userId, ct);
        if (profile is null)
        {
            return Results.NotFound();
        }

        profile.Update(request.DisplayName, request.LearningLevel, clock.UtcNow);
        await db.SaveChangesAsync(ct);
        return Results.Ok(await LoadMeAsync(db, userId, ct));
    }

    internal static async Task<IResult> UpdatePreferencesAsync(
        UpdatePreferencesRequest request, ICurrentUser currentUser, AppDbContext db, IClock clock, CancellationToken ct)
    {
        var userId = currentUser.UserId;
        var preferences = await db.UserPreferences.SingleOrDefaultAsync(p => p.UserId == userId, ct);
        if (preferences is null)
        {
            return Results.NotFound();
        }

        var now = clock.UtcNow;
        preferences.Update(
            request.Language,
            request.ThemeMode,
            request.TimeZoneId,
            request.DailyTaskLimit,
            request.PreferredTaskDurationMinutes,
            request.NotificationsEnabled,
            request.QuietHoursStart,
            request.QuietHoursEnd,
            now);
        preferences.SetLocation(request.Location.Name, request.Location.Latitude, request.Location.Longitude, request.Location.Source, now);
        await db.SaveChangesAsync(ct);
        return Results.Ok(await LoadMeAsync(db, userId, ct));
    }

    internal static async Task<IResult> CompleteOnboardingAsync(
        CompleteOnboardingRequest request, ICurrentUser currentUser, AppDbContext db, IClock clock, CancellationToken ct)
    {
        var userId = currentUser.UserId;
        var profile = await db.UserProfiles.SingleOrDefaultAsync(p => p.UserId == userId, ct);
        var preferences = await db.UserPreferences.SingleOrDefaultAsync(p => p.UserId == userId, ct);
        if (profile is null || preferences is null)
        {
            return Results.NotFound();
        }

        var now = clock.UtcNow;
        profile.Update(request.DisplayName, request.LearningLevel, now);
        preferences.Update(
            request.Language,
            preferences.ThemeMode,
            request.TimeZoneId,
            request.DailyTaskLimit,
            request.PreferredTaskDurationMinutes,
            request.NotificationsEnabled,
            preferences.QuietHoursStart,
            preferences.QuietHoursEnd,
            now);
        preferences.SetLocation(request.Location.Name, request.Location.Latitude, request.Location.Longitude, request.Location.Source, now);
        profile.CompleteOnboarding(now);

        await db.SaveChangesAsync(ct); // one transaction for profile + preferences + completion
        return Results.Ok(await LoadMeAsync(db, userId, ct));
    }

    private static async Task<MeResponse?> LoadMeAsync(AppDbContext db, Guid userId, CancellationToken ct)
    {
        var email = await db.Users.Where(u => u.Id == userId).Select(u => u.Email).SingleOrDefaultAsync(ct);
        var profile = await db.UserProfiles.AsNoTracking().SingleOrDefaultAsync(p => p.UserId == userId, ct);
        var preferences = await db.UserPreferences.AsNoTracking().SingleOrDefaultAsync(p => p.UserId == userId, ct);
        if (email is null || profile is null || preferences is null)
        {
            return null;
        }

        return new MeResponse(
            userId,
            email,
            new ProfileDto(profile.DisplayName, profile.LearningLevel, profile.OnboardingCompletedAtUtc, profile.UpdatedAtUtc),
            new PreferencesDto(
                preferences.Language,
                preferences.ThemeMode,
                preferences.TimeZoneId,
                new LocationDto(preferences.LocationName, preferences.Latitude, preferences.Longitude, preferences.LocationSource),
                preferences.DailyTaskLimit,
                preferences.PreferredTaskDurationMinutes,
                preferences.NotificationsEnabled,
                preferences.QuietHoursStart,
                preferences.QuietHoursEnd,
                preferences.UpdatedAtUtc));
    }
}
