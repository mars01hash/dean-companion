using System.Net;
using System.Net.Http.Json;
using DeenCompanion.API.Health;
using DeenCompanion.IntegrationTests.Infrastructure;

namespace DeenCompanion.IntegrationTests;

[Collection(ApiTestGroup.Name)]
public sealed class HealthEndpointTests(ApiFactory factory)
{
    [Fact]
    public async Task Get_health_v1_returns_healthy_including_database()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/api/v1/health", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<HealthResponse>(ApiClient.Json);
        Assert.NotNull(body);
        Assert.Equal("Healthy", body.Status);
        Assert.Equal(HealthEndpoints.ServiceName, body.Service);
        Assert.Contains(body.Checks, c => c.Name == "self" && c.Status == "Healthy");
        Assert.Contains(body.Checks, c => c.Name == "database" && c.Status == "Healthy");
        Assert.Equal(TimeSpan.Zero, body.TimestampUtc.Offset);
    }

    [Fact]
    public async Task Get_health_reports_supported_api_versions()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/api/v1/health", UriKind.Relative));

        Assert.True(response.Headers.TryGetValues("api-supported-versions", out var versions));
        Assert.Contains("1.0", versions);
    }

    [Fact]
    public async Task Unknown_api_version_is_rejected()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/api/v9/health", UriKind.Relative));

        Assert.False(response.IsSuccessStatusCode);
    }

    [Fact]
    public async Task OpenApi_document_declares_bearer_auth_and_examples()
    {
        using var client = factory.CreateClient();

        var json = await client.GetStringAsync(new Uri("/openapi/v1.json", UriKind.Relative));
        using var doc = System.Text.Json.JsonDocument.Parse(json);
        var root = doc.RootElement;

        var scheme = root.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer");
        Assert.Equal("bearer", scheme.GetProperty("scheme").GetString());

        var paths = root.GetProperty("paths");
        Assert.True(paths.GetProperty("/api/v1/users/me").GetProperty("get").TryGetProperty("security", out _));
        Assert.False(paths.GetProperty("/api/v1/auth/login").GetProperty("post").TryGetProperty("security", out _));

        var schemas = root.GetProperty("components").GetProperty("schemas");
        foreach (var name in new[] { "RegisterRequest", "LoginRequest", "AuthResponse", "MeResponse", "UpdatePreferencesRequest" })
        {
            Assert.True(schemas.GetProperty(name).TryGetProperty("examples", out _), $"{name} has no example");
        }
    }

    [Fact]
    public async Task OpenApi_document_lists_phase_2_routes_in_development()
    {
        using var client = factory.CreateClient();

        var json = await client.GetStringAsync(new Uri("/openapi/v1.json", UriKind.Relative));

        foreach (var route in new[]
        {
            "/api/v1/health", "/api/v1/auth/register", "/api/v1/auth/login", "/api/v1/auth/refresh",
            "/api/v1/auth/logout", "/api/v1/users/me", "/api/v1/users/me/profile", "/api/v1/users/me/preferences",
        })
        {
            Assert.Contains($"\"{route}\"", json, StringComparison.Ordinal);
        }
    }
}
