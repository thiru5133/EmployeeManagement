using System.Text;
using System.Threading.RateLimiting;
using Azure.Identity;
using Azure.Storage.Blobs;
using EmployeeManagement.API.Data;
using EmployeeManagement.API.HealthChecks;
using EmployeeManagement.API.Middleware;
using EmployeeManagement.API.Options;
using EmployeeManagement.API.Repositories;
using EmployeeManagement.API.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// ─── Service Registration (DI Container) ────────────────────────────────────
builder.Services.AddControllers();

// CORS — allow Swagger UI and any local frontend to call the API
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader());
});

// Phase 3 (Task 19): Audit & soft-delete interceptor + TimeProvider
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<AuditAndSoftDeleteInterceptor>();

// EF Core — Scoped by default (one DbContext per HTTP request)
builder.Services.AddDbContext<AppDbContext>((sp, options) =>
    options.UseSqlServer(
            builder.Configuration.GetConnectionString("DefaultConnection")
        )
        .AddInterceptors(sp.GetRequiredService<AuditAndSoftDeleteInterceptor>())
);

// Day 7: Register our Employee Service (Scoped)
builder.Services.AddScoped<IEmployeeService, EmployeeService>();

// Day 8: Register the Repository (Scoped)
builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();

// Department layered architecture (Scoped)
builder.Services.AddScoped<IDepartmentRepository, DepartmentRepository>();
builder.Services.AddScoped<IDepartmentService, DepartmentService>();

// Day 10: Register Auth Service (Scoped)
builder.Services.AddScoped<IAuthService, AuthService>();

// Phase 6: Azure Blob Storage (passwordless via Managed Identity / DefaultAzureCredential)
builder.Services
    .AddOptions<BlobStorageOptions>()
    .Bind(builder.Configuration.GetSection(BlobStorageOptions.SectionName));

builder.Services.AddSingleton<IBlobStorageService>(sp =>
{
    var options = sp.GetRequiredService<IOptions<BlobStorageOptions>>();
    var logger = sp.GetRequiredService<ILogger<BlobStorageService>>();
    var storage = options.Value;

    BlobServiceClient? client = null;
    if (!string.IsNullOrWhiteSpace(storage.ConnectionString))
    {
        client = new BlobServiceClient(storage.ConnectionString);
    }
    else if (!string.IsNullOrWhiteSpace(storage.AccountName))
    {
        var blobEndpoint = new Uri($"https://{storage.AccountName}.blob.core.windows.net");
        client = new BlobServiceClient(blobEndpoint, new DefaultAzureCredential());
    }

    return new BlobStorageService(options, logger, client);
});

// Task 7: Strongly-typed JWT Options with Data Annotations validation on startup
builder.Services
    .AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection(JwtOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

// Day 10: JWT Authentication & Authorization Configuration
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer();

builder.Services
    .AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>>((options, jwtOptions) =>
    {
        var jwt = jwtOptions.Value;
        var keyBytes = Encoding.UTF8.GetBytes(jwt.Key);

        options.RequireHttpsMetadata = false;
        options.SaveToken = true;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(keyBytes),
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

// Phase 2 (Task 13): In-memory cache (used by DepartmentService)
builder.Services.AddMemoryCache();

// Phase 2 (Task 11): Health Checks (liveness + SQL Server readiness)
builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("sqlserver", tags: ["ready"]);

// Phase 2 (Task 10): Built-in Rate Limiting (global + stricter auth policy)
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // General API limiter: 100 requests per minute per client IP
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 100,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));

    // Stricter policy for login/register endpoints: 10 requests per minute per client IP
    options.AddPolicy("auth", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});

// Swagger with JWT Support
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Employee Management API",
        Version = "v1",
        Description = "ASP.NET Core Web API — Week 2 Training (Gate 2 Checkpoint: Full Layered Architecture & Security)"
    });

    // Day 10: Add Bearer Authentication UI to Swagger
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter 'Bearer' [space] and your valid JWT token.\n\nExample: Bearer eyJhbGciOi..."
    });

    options.AddSecurityRequirement(doc => new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecuritySchemeReference("Bearer", doc),
            new List<string>()
        }
    });
});

var app = builder.Build();

// Auto-apply EF Core migrations on startup in Development (or when Database:AutoMigrate=true).
// In multi-replica production, prefer CI/CD migration bundles or idempotent SQL scripts.
if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Database:AutoMigrate"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (db.Database.IsRelational())
    {
        await db.Database.MigrateAsync();
    }
}

// ─── Middleware Pipeline ─────────────────────────────────────────────────────
// Order matters! Each middleware wraps the next.
// Think of it as an onion — request goes in from outside, response comes back out.

// Phase 2 (Task 12): Correlation ID — must run FIRST so all logs & errors share the same ID
app.UseMiddleware<CorrelationIdMiddleware>();

// Day 8: Global Exception Handling middleware — catches ALL unhandled exceptions
// and returns RFC 7807 ProblemDetails JSON.
app.UseMiddleware<GlobalExceptionMiddleware>();

// Day 7: Custom logging middleware — logs request & response metadata safely
app.UseMiddleware<RequestLoggingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Only redirect to HTTPS when running the https profile (not http-only dev profile)
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseCors("AllowAll");

// Phase 2 (Task 10): Rate limiting (after CORS so 429 includes CORS headers)
app.UseRateLimiter();

// Day 10: Authentication MUST come before Authorization!
app.UseAuthentication();
app.UseAuthorization();

// Phase 2 (Task 11): Health check probes (exempt from rate limiting)
app.MapHealthChecks("/health", new HealthCheckOptions
{
    Predicate = _ => false
}).DisableRateLimiting();

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready"),
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new
        {
            status = report.Status.ToString(),
            totalDurationMs = report.TotalDuration.TotalMilliseconds,
            checks = report.Entries.Select(entry => new
            {
                name = entry.Key,
                status = entry.Value.Status.ToString(),
                description = entry.Value.Description,
                durationMs = entry.Value.Duration.TotalMilliseconds
            })
        });
    }
}).DisableRateLimiting();

app.MapControllers();

app.Run();

// Required so WebApplicationFactory<Program> can bootstrap the API in integration tests.
public partial class Program { }
