using DeenCompanion.Domain.Users;
using Microsoft.AspNetCore.Http;

namespace DeenCompanion.Application.Common.Http;

/// <summary>
/// Content language for a request: the first supported language in the
/// Accept-Language header (bn, ar, en), otherwise the user's saved preference
/// (API_SPECIFICATION §1). The app sends its current UI language, so content
/// switches immediately even before the preference change reaches the server.
/// </summary>
public static class RequestLanguage
{
    public static string Resolve(HttpRequest request, string preferenceLanguage)
    {
        ArgumentNullException.ThrowIfNull(request);
        foreach (var value in request.GetTypedHeaders().AcceptLanguage.OrderByDescending(v => v.Quality ?? 1))
        {
            var primary = value.Value.Value?.Split('-')[0].ToLowerInvariant();
            if (SupportedLanguages.IsSupported(primary))
            {
                return primary!;
            }
        }

        return SupportedLanguages.IsSupported(preferenceLanguage) ? preferenceLanguage : SupportedLanguages.English;
    }
}
