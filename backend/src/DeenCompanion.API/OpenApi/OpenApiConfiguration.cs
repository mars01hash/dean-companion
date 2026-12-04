using System.Text.Json.Nodes;
using DeenCompanion.Modules.Identity;
using DeenCompanion.Modules.UserProfile;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace DeenCompanion.API.OpenApi;

/// <summary>
/// OpenAPI additions: the Bearer security scheme (so Swagger UI can call
/// protected endpoints) and example payloads for request/response DTOs.
/// Examples use placeholder values only.
/// </summary>
public static class OpenApiConfiguration
{
    private const string BearerScheme = "Bearer";

    public static void Configure(OpenApiOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.AddDocumentTransformer(AddBearerSchemeAsync);
        options.AddOperationTransformer(AddSecurityRequirementAsync);
        options.AddSchemaTransformer(AddExamplesAsync);
    }

    private static Task AddBearerSchemeAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes[BearerScheme] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Access token from POST /api/v1/auth/login, /register or /refresh.",
        };
        return Task.CompletedTask;
    }

    private static Task AddSecurityRequirementAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        var metadata = context.Description.ActionDescriptor.EndpointMetadata;
        var requiresAuth = metadata.OfType<IAuthorizeData>().Any() && !metadata.OfType<IAllowAnonymous>().Any();
        if (requiresAuth)
        {
            operation.Security ??= [];
            operation.Security.Add(new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference(BearerScheme, context.Document)] = [],
            });
        }

        return Task.CompletedTask;
    }

    private static readonly Dictionary<Type, string> Examples = new()
    {
        [typeof(RegisterRequest)] = """
            {"email":"amina@example.com","password":"a-long-passphrase","displayName":"Amina","language":"bn",
             "device":{"installId":"7d0f1c9e-2b8a-4a51-9c35-0e6f1f1b2a10","platform":"Android","name":"Pixel 7"}}
            """,
        [typeof(LoginRequest)] = """
            {"email":"amina@example.com","password":"a-long-passphrase",
             "device":{"installId":"7d0f1c9e-2b8a-4a51-9c35-0e6f1f1b2a10","platform":"Android","name":null}}
            """,
        [typeof(RefreshRequest)] = """{"refreshToken":"<opaque refresh token>"}""",
        [typeof(AuthResponse)] = """
            {"accessToken":"<jwt>","accessTokenExpiresAtUtc":"2026-12-04T12:15:00+00:00",
             "refreshToken":"<opaque refresh token>","refreshTokenExpiresAtUtc":"2027-01-03T12:00:00+00:00",
             "tokenType":"Bearer","userId":"0b6e3a0e-7f1d-4a3c-9a55-2f0d8c1e4b21"}
            """,
        [typeof(UpdateProfileRequest)] = """{"displayName":"Amina","learningLevel":"Beginner"}""",
        [typeof(UpdatePreferencesRequest)] = """
            {"language":"bn","themeMode":"System","timeZoneId":"Asia/Dhaka","dailyTaskLimit":3,
             "preferredTaskDurationMinutes":5,"notificationsEnabled":false,"quietHoursStart":"22:00:00","quietHoursEnd":"05:30:00"}
            """,
        [typeof(MeResponse)] = """
            {"userId":"0b6e3a0e-7f1d-4a3c-9a55-2f0d8c1e4b21","email":"amina@example.com",
             "profile":{"displayName":"Amina","learningLevel":"Beginner","updatedAtUtc":"2026-12-04T12:00:00+00:00"},
             "preferences":{"language":"bn","themeMode":"System","timeZoneId":"Asia/Dhaka","dailyTaskLimit":3,
               "preferredTaskDurationMinutes":5,"notificationsEnabled":false,"quietHoursStart":null,"quietHoursEnd":null,
               "updatedAtUtc":"2026-12-04T12:00:00+00:00"}}
            """,
    };

    private static Task AddExamplesAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        if (Examples.TryGetValue(context.JsonTypeInfo.Type, out var json) && JsonNode.Parse(json) is { } example)
        {
            // OpenAPI 3.1 / JSON Schema "examples" array.
            schema.Examples = [example];
        }

        return Task.CompletedTask;
    }
}
