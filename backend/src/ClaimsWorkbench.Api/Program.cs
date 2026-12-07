using System.Text.Json.Serialization;
using ClaimsWorkbench.Api.Common.Auth;
using ClaimsWorkbench.Api.Common.Errors;
using ClaimsWorkbench.Api.Common.Logging;
using ClaimsWorkbench.Api.Common.OpenApi;
using ClaimsWorkbench.Api.Domain;
using ClaimsWorkbench.Api.Infrastructure;
using ClaimsWorkbench.Api.Infrastructure.Policies;
using ClaimsWorkbench.Api.Infrastructure.Repairers;
using ClaimsWorkbench.Api.Infrastructure.Seed;
using ClaimsWorkbench.Api.Infrastructure.Storage;
using ClaimsWorkbench.Api.Repositories;
using ClaimsWorkbench.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.EntityFrameworkCore;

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
    // Validation error keys use the JSON (camelCase) names, e.g. "email" not "Email".
    .AddControllers(o => o.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider()))
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// The OpenAPI generator reads these (minimal-API) JSON options, not the MVC ones above. Without the
// converter here, enums would be documented as integers although the API reads and writes strings.
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddWorkbenchProblemDetails();
builder.Services.AddOpenApi(o =>
{
    // No Authorize button: after POST /auth/login in Swagger UI the browser holds the HttpOnly session
    // cookie and sends it on every call (Swagger is served from the API's own origin).
    // Short labels for every route/query parameter, kept in one table.
    o.AddOperationTransformer<ParameterDocsTransformer>();
    o.AddSchemaTransformer<EnumSchemaTransformer>();
});
builder.Services.AddSingleton(TimeProvider.System);

var connectionString = builder.Configuration.GetConnectionString("Claims")
    ?? throw new InvalidOperationException("Connection string 'ConnectionStrings:Claims' is not configured.");
builder.Services.AddDbContext<ClaimsDbContext>(o => o.UseNpgsql(connectionString));
// Note: EnableSensitiveDataLogging is deliberately never called (CLAUDE.md §8a).

// Identity: users, roles, password hashing and lockout (default: 5 failures → 5 minutes).
builder.Services
    .AddIdentityCore<AppUser>()
    .AddRoles<IdentityRole<Guid>>()
    .AddEntityFrameworkStores<ClaimsDbContext>();

// Authentication: JWT bearer. Inbound claim mapping off, so "sub"/"role" are read as issued.
var jwtOptions = JwtOptions.FromConfiguration(builder.Configuration);
builder.Services.AddSingleton(jwtOptions);
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.MapInboundClaims = false;
        o.TokenValidationParameters = TokenService.ValidationParameters(jwtOptions);
        // The browser sends the token in the HttpOnly session cookie; an Authorization header still works.
        o.Events = new JwtBearerEvents { OnMessageReceived = AuthCookie.ReadToken };
    });

// Every endpoint requires an authenticated user unless it opts out with [AllowAnonymous] (CLAUDE.md §8).
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

// Feature services (controller → service → repository, CLAUDE.md §4)
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IClaimService, ClaimService>();
builder.Services.AddScoped<IClaimRepository, ClaimRepository>();
builder.Services.AddScoped<IAdjusterRepository, AdjusterRepository>();
builder.Services.AddScoped<IActivityService, ActivityService>();
builder.Services.AddScoped<IActivityRepository, ActivityRepository>();
builder.Services.AddScoped<IDocumentService, DocumentService>();
builder.Services.AddScoped<IDocumentRepository, DocumentRepository>();
builder.Services.AddScoped<IMessageService, MessageService>();
builder.Services.AddScoped<IMessageRepository, MessageRepository>();
builder.Services.AddScoped<IReferenceService, ReferenceService>();
builder.Services.AddScoped<IRepairerRepository, RepairerRepository>();

// Outside systems behind interfaces (CLAUDE.md §4)
builder.Services.AddScoped<IPolicyService, SeededPolicyService>();
builder.Services.AddSingleton<IFileStorage, LocalFileStorage>();
builder.Services.AddSingleton<IRepairerGateway, FakeRepairerGateway>();

builder.Services.AddSingleton(MarketCatalog.FromConfiguration(builder.Configuration));
builder.Services.AddScoped<DevDataSeeder>();

builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database");

const string AngularCorsPolicy = "Angular";
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(o => o.AddPolicy(AngularCorsPolicy, p => p
    .WithOrigins(allowedOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials()   // the session cookie; requires the explicit origin list above
    .WithExposedHeaders("ETag", "Location", TraceIdMiddleware.HeaderName)));

// ---- Pipeline ----
var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    await DevDataSeeder.RunAsync(app.Services);   // migrations + seed, Development only (CLAUDE.md §6)
}

app.UseMiddleware<TraceIdMiddleware>();   // X-Trace-Id on every response, errors included
app.UseExceptionHandler();                // unhandled → generic 500 ProblemDetails, detail in the log only
app.UseStatusCodePages();                 // empty 4xx bodies (401/403 challenges) → ProblemDetails

if (app.Environment.IsDevelopment())
{
    // Swagger UI is static files served by middleware, not an endpoint, so it sits before authorization
    // (the fallback policy would otherwise answer 401). It reads the built-in /openapi/v1.json.
    app.UseSwaggerUI(o =>
    {
        o.SwaggerEndpoint("/openapi/v1.json", "Claims Workbench API v1");
        o.RoutePrefix = "swagger";
        o.DocumentTitle = "Claims Workbench API";
    });
}

app.UseRouting();
app.UseMiddleware<RequestSummaryMiddleware>();
app.UseCors(AngularCorsPolicy);
app.UseAuthentication();
app.UseMiddleware<UserScopeMiddleware>(); // UserId in the log scope once authenticated
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();   // /openapi/v1.json, shown by Swagger UI at /swagger
}

app.MapHealthChecks("/health").AllowAnonymous();
app.MapControllers();

app.Run();

/// <summary>Exposed for WebApplicationFactory in integration tests.</summary>
public partial class Program;
