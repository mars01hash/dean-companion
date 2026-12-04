using System.Globalization;
using System.Text.Json.Serialization;
using Asp.Versioning;
using DeenCompanion.API.Errors;
using DeenCompanion.API.Health;
using DeenCompanion.API.OpenApi;
using DeenCompanion.API.Startup;
using DeenCompanion.Application;
using DeenCompanion.Infrastructure;
using DeenCompanion.Modules.Identity;
using DeenCompanion.Modules.Prayer;
using DeenCompanion.Modules.Quran;
using DeenCompanion.Modules.Quran.Quiz;
using DeenCompanion.Modules.Tasks;
using DeenCompanion.Modules.UserProfile;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Serilog;
using Serilog.Formatting.Compact;

var builder = WebApplication.CreateBuilder(args);

// Configuration: appsettings.json -> appsettings.{Environment}.json -> user secrets (Development)
// -> environment variables (e.g. ConnectionStrings__DefaultConnection) -> command line.
// No secrets live in appsettings files; see backend/.env.example.

// ---------- Structured logging ----------
builder.Services.AddSerilog((services, logger) =>
{
    logger.ReadFrom.Configuration(builder.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .Enrich.WithProperty("Application", HealthEndpoints.ServiceName);

    if (builder.Environment.IsDevelopment())
    {
        logger.WriteTo.Console(formatProvider: CultureInfo.InvariantCulture);
    }
    else
    {
        logger.WriteTo.Console(new RenderedCompactJsonFormatter());
    }
});

// ---------- Error handling ----------
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = ctx =>
        ctx.ProblemDetails.Extensions["traceId"] = ctx.HttpContext.TraceIdentifier;
});
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// ---------- API versioning + OpenAPI ----------
builder.Services
    .AddApiVersioning(options =>
    {
        options.DefaultApiVersion = new ApiVersion(1, 0);
        options.ReportApiVersions = true;
        options.ApiVersionReader = new UrlSegmentApiVersionReader();
    })
    .AddApiExplorer(options =>
    {
        options.GroupNameFormat = "'v'VVV";
        options.SubstituteApiVersionInUrl = true;
    })
    // One OpenAPI document per API version (Asp.Versioning.OpenApi), with the
    // Bearer scheme and example payloads.
    .AddOpenApi(options => OpenApiConfiguration.Configure(options.Document));

// ---------- Health checks ----------
// Database check is added in Phase 2 together with SQL Server.
builder.Services.AddHealthChecks()
    .AddCheck("self", () => HealthCheckResult.Healthy("API process is running."));

// ---------- CORS (needed for the Expo web build during development) ----------
const string CorsPolicy = "AppClients";
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddPolicy(CorsPolicy, policy =>
{
    if (allowedOrigins.Length > 0)
    {
        policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod();
    }
}));

// ---------- JSON: strict request bodies ----------
builder.Services.ConfigureHttpJsonOptions(options =>
{
    // Unknown properties are rejected, so a client cannot smuggle fields such as
    // "userId" into a request body.
    options.SerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

// ---------- Application layers and modules ----------
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddIdentityModule(builder.Configuration);
builder.Services.AddUserProfileModule();
builder.Services.AddPrayerModule();
builder.Services.AddTasksModule();
builder.Services.AddQuranModule();

var app = builder.Build();

await DatabaseInitializer.InitializeAsync(app);

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseSerilogRequestLogging();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().WithDocumentPerVersion(); // /openapi/v1.json
    app.UseSwaggerUI(options =>
    {
        foreach (var description in app.DescribeApiVersions())
        {
            options.SwaggerEndpoint(
                $"/openapi/{description.GroupName}.json",
                $"Deen Companion API {description.GroupName}");
        }

        options.RoutePrefix = "swagger";
    });
}
else
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseCors(CorsPolicy);
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

var api = app.NewVersionedApi("DeenCompanion");
var v1 = api.MapGroup("/api/v{version:apiVersion}").HasApiVersion(1.0);
v1.MapHealthEndpoints();
v1.MapIdentityEndpoints();
v1.MapUserProfileEndpoints();
v1.MapPrayerEndpoints();
v1.MapTaskEndpoints();
v1.MapQuranEndpoints();
v1.MapQuizEndpoints();

await app.RunAsync();

/// <summary>Exposed for WebApplicationFactory integration tests.</summary>
public partial class Program;
