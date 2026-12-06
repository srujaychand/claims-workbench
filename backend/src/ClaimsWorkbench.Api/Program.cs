using System.Text.Json.Serialization;
using ClaimsWorkbench.Api.Common.Errors;
using ClaimsWorkbench.Api.Common.Logging;
using ClaimsWorkbench.Api.Domain;
using ClaimsWorkbench.Api.Infrastructure;
using ClaimsWorkbench.Api.Infrastructure.Seed;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// ---- Logging: built-in JSON console, scopes on (CLAUDE.md §8a) ----
// TraceId/SpanId are added to every log scope by the default ActivityTrackingOptions.
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole(o =>
{
    o.IncludeScopes = true;
    o.UseUtcTimestamp = true;
    o.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ ";
});

// ---- Services ----
builder.Services
    .AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddWorkbenchProblemDetails();
builder.Services.AddOpenApi();

var connectionString = builder.Configuration.GetConnectionString("Claims")
    ?? throw new InvalidOperationException("Connection string 'ConnectionStrings:Claims' is not configured.");
builder.Services.AddDbContext<ClaimsDbContext>(o => o.UseNpgsql(connectionString));
// Note: EnableSensitiveDataLogging is deliberately never called (CLAUDE.md §8a).

// Identity data model (users, roles, password hashing). JWT login is added in build step 5.
builder.Services
    .AddIdentityCore<AppUser>()
    .AddRoles<IdentityRole<Guid>>()
    .AddEntityFrameworkStores<ClaimsDbContext>();

builder.Services.AddSingleton(MarketCatalog.FromConfiguration(builder.Configuration));
builder.Services.AddScoped<DevDataSeeder>();

builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database");

const string AngularCorsPolicy = "Angular";
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(o => o.AddPolicy(AngularCorsPolicy, p => p
    .WithOrigins(allowedOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()
    .WithExposedHeaders("ETag", "Location", TraceIdMiddleware.HeaderName)));

// ---- Pipeline ----
var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    await DevDataSeeder.RunAsync(app.Services);   // migrations + seed, Development only (CLAUDE.md §6)
}

app.UseMiddleware<TraceIdMiddleware>();   // X-Trace-Id on every response, errors included
app.UseExceptionHandler();                // unhandled → generic 500 ProblemDetails, detail in the log only
app.UseStatusCodePages();                 // empty 4xx bodies → ProblemDetails

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();                     // /openapi/v1.json
    app.MapScalarApiReference();          // /scalar/v1
}

app.UseRouting();
app.UseMiddleware<RequestSummaryMiddleware>();
app.UseCors(AngularCorsPolicy);
app.UseAuthorization();

app.MapHealthChecks("/health");
app.MapControllers();

app.Run();

/// <summary>Exposed for WebApplicationFactory in integration tests.</summary>
public partial class Program;
