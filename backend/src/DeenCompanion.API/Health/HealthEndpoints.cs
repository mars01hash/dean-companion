using DeenCompanion.Application.Common;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace DeenCompanion.API.Health;

/// <summary>Overall service health returned by <c>GET /api/v1/health</c>.</summary>
/// <param name="Status">Healthy, Degraded or Unhealthy.</param>
/// <param name="Service">Service name.</param>
/// <param name="Version">Assembly version of the running API.</param>
/// <param name="TimestampUtc">Server time (UTC) when the check ran.</param>
/// <param name="Checks">Individual check results.</param>
public sealed record HealthResponse(
    string Status,
    string Service,
    string Version,
    DateTimeOffset TimestampUtc,
    IReadOnlyList<HealthCheckEntry> Checks);

/// <summary>Result of one registered health check.</summary>
public sealed record HealthCheckEntry(string Name, string Status, string? Description);

public static class HealthEndpoints
{
    public const string ServiceName = "DeenCompanion.API";

    public static RouteGroupBuilder MapHealthEndpoints(this RouteGroupBuilder group)
    {
        group.MapGet("/health", GetHealthAsync)
            .WithName("GetHealth")
            .WithTags("Health")
            .WithSummary("Service health")
            .WithDescription("Returns the API's health and the result of each registered check. Anonymous.")
            .Produces<HealthResponse>(StatusCodes.Status200OK)
            .Produces<HealthResponse>(StatusCodes.Status503ServiceUnavailable)
            .AllowAnonymous();

        return group;
    }

    internal static async Task<IResult> GetHealthAsync(
        HealthCheckService healthChecks,
        IClock clock,
        CancellationToken cancellationToken)
    {
        var report = await healthChecks.CheckHealthAsync(cancellationToken);

        var response = new HealthResponse(
            Status: report.Status.ToString(),
            Service: ServiceName,
            Version: typeof(HealthEndpoints).Assembly.GetName().Version?.ToString() ?? "unknown",
            TimestampUtc: clock.UtcNow,
            Checks: report.Entries
                .Select(e => new HealthCheckEntry(e.Key, e.Value.Status.ToString(), e.Value.Description))
                .ToList());

        var statusCode = report.Status == HealthStatus.Unhealthy
            ? StatusCodes.Status503ServiceUnavailable
            : StatusCodes.Status200OK;

        return Results.Json(response, statusCode: statusCode);
    }
}
