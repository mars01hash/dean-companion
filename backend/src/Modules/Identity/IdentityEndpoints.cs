using DeenCompanion.Application.Common;
using DeenCompanion.Application.Common.Http;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DeenCompanion.Modules.Identity;

public static class IdentityEndpoints
{
    public const string AuthRateLimitPolicy = "auth";

    public static RouteGroupBuilder MapIdentityEndpoints(this RouteGroupBuilder v1)
    {
        ArgumentNullException.ThrowIfNull(v1);
        var auth = v1.MapGroup("/auth").WithTags("Auth");

        auth.MapPost("/register", async (RegisterRequest request, AuthService service, CancellationToken ct) =>
                ToHttp(await service.RegisterAsync(request, ct), StatusCodes.Status201Created))
            .WithName("Register")
            .WithSummary("Create an account and start a session")
            .WithValidation<RegisterRequest>()
            .Produces<AuthResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .AllowAnonymous()
            .RequireRateLimiting(AuthRateLimitPolicy);

        auth.MapPost("/login", async (LoginRequest request, AuthService service, CancellationToken ct) =>
                ToHttp(await service.LoginAsync(request, ct), StatusCodes.Status200OK))
            .WithName("Login")
            .WithSummary("Sign in with email and password")
            .WithValidation<LoginRequest>()
            .Produces<AuthResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .AllowAnonymous()
            .RequireRateLimiting(AuthRateLimitPolicy);

        auth.MapPost("/refresh", async (RefreshRequest request, AuthService service, CancellationToken ct) =>
                ToHttp(await service.RefreshAsync(request, ct), StatusCodes.Status200OK))
            .WithName("RefreshToken")
            .WithSummary("Exchange a refresh token for new tokens (the old refresh token becomes invalid)")
            .WithValidation<RefreshRequest>()
            .Produces<AuthResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .AllowAnonymous()
            .RequireRateLimiting(AuthRateLimitPolicy);

        auth.MapPost("/logout", async (ICurrentUser currentUser, AuthService service, CancellationToken ct) =>
            {
                if (currentUser.SessionId is not { } sessionId)
                {
                    return Results.Unauthorized();
                }

                await service.LogoutAsync(currentUser.UserId, sessionId, ct);
                return Results.NoContent();
            })
            .WithName("Logout")
            .WithSummary("End the current session (revokes its refresh tokens and access tokens)")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .RequireAuthorization();

        return v1;
    }

    private static IResult ToHttp(AuthResult result, int successStatus)
    {
        if (result.Response is { } response)
        {
            return successStatus == StatusCodes.Status201Created
                ? Results.Created((string?)null, response)
                : Results.Ok(response);
        }

        return result.Failure switch
        {
            AuthFailure.EmailAlreadyRegistered => Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "An account with this email already exists."),
            AuthFailure.PasswordRejected => Results.ValidationProblem(
                result.Errors?.ToDictionary(e => e.Key, e => e.Value) ?? [],
                title: "The password does not meet the requirements."),
            AuthFailure.InvalidCredentials => Results.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Invalid email or password."),
            _ => Results.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "The session has expired. Please sign in again."),
        };
    }
}
