using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DeenCompanion.Modules.Identity;
using DeenCompanion.Modules.UserProfile;

namespace DeenCompanion.IntegrationTests.Infrastructure;

/// <summary>Small typed helper over HttpClient for the auth and user endpoints.</summary>
public sealed class ApiClient(HttpClient http)
{
    public const string ValidPassword = "correct-horse-battery";

    public static readonly JsonSerializerOptions Json = CreateJsonOptions();

    public HttpClient Http => http;

    public static string NewEmail(string prefix = "user") => $"{prefix}-{Guid.NewGuid():N}@example.test";

    public Task<HttpResponseMessage> RegisterRawAsync(object body) =>
        http.PostAsJsonAsync(new Uri("/api/v1/auth/register", UriKind.Relative), body, Json);

    public async Task<(string Email, AuthResponse Auth)> RegisterAsync(string? email = null, string? language = null, string? displayName = null)
    {
        email ??= NewEmail();
        using var response = await RegisterRawAsync(new { email, password = ValidPassword, displayName, language });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (email, (await response.Content.ReadFromJsonAsync<AuthResponse>(Json))!);
    }

    public Task<HttpResponseMessage> LoginRawAsync(string email, string password) =>
        http.PostAsJsonAsync(new Uri("/api/v1/auth/login", UriKind.Relative), new { email, password }, Json);

    public Task<HttpResponseMessage> RefreshRawAsync(string refreshToken) =>
        http.PostAsJsonAsync(new Uri("/api/v1/auth/refresh", UriKind.Relative), new { refreshToken }, Json);

    public async Task<AuthResponse> RefreshAsync(string refreshToken)
    {
        using var response = await RefreshRawAsync(refreshToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AuthResponse>(Json))!;
    }

    public async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, string? accessToken, object? body = null)
    {
        using var request = new HttpRequestMessage(method, new Uri(path, UriKind.Relative));
        if (accessToken is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        if (body is not null)
        {
            request.Content = JsonContent.Create(body, options: Json);
        }

        return await http.SendAsync(request);
    }

    public async Task<MeResponse> GetMeAsync(string accessToken)
    {
        using var response = await SendAsync(HttpMethod.Get, "/api/v1/users/me", accessToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<MeResponse>(Json))!;
    }

    public static object ValidPreferences(string language = "bn", string timeZoneId = "Asia/Dhaka") => new
    {
        language,
        themeMode = "Dark",
        timeZoneId,
        location = new { name = "Sylhet, Bangladesh", latitude = 24.8949m, longitude = 91.8687m, source = "Preset" },
        dailyTaskLimit = 4,
        preferredTaskDurationMinutes = 10,
        notificationsEnabled = true,
        quietHoursStart = "22:00:00",
        quietHoursEnd = "05:30:00",
    };

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}
