using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Threading.RateLimiting;
using ITHelpDesk.API.Authorization;
using ITHelpDesk.API.Filters;
using ITHelpDesk.API.Middleware;
using ITHelpDesk.Application;
using ITHelpDesk.Domain.Constants;
using ITHelpDesk.Domain.Entities;
using ITHelpDesk.Infrastructure;
using ITHelpDesk.Infrastructure.Data;
using ITHelpDesk.Infrastructure.Hubs;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using QuestPDF.Infrastructure;
using Serilog;

QuestPDF.Settings.License = LicenseType.Community;

var builder = WebApplication.CreateBuilder(args);

var renderPort = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(renderPort))
{
    if (!int.TryParse(renderPort, out var port) || port is < 1 or > 65535)
    {
        throw new InvalidOperationException("The PORT environment variable must be a valid TCP port.");
    }

    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
}

builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File(
        path: "logs/ithelpdesk-.log",
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 14));

builder.Services.AddHttpContextAccessor();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequiredLength = 10;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;

    options.User.RequireUniqueEmail = true;
    options.SignIn.RequireConfirmedEmail = true;

    options.Lockout.AllowedForNewUsers = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders();

var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || Encoding.UTF8.GetByteCount(jwtKey) < 32)
{
    if (!EF.IsDesignTime)
    {
        throw new InvalidOperationException(
            "Jwt:Key must be configured via user-secrets or environment variables and be at least 32 bytes long.");
    }

    jwtKey = new string('0', 32);
}

var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "ITHelpDesk.API";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "ITHelpDesk.Client";

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtIssuer,
        ValidAudience = jwtAudience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
        ClockSkew = TimeSpan.FromMinutes(1)
    };

    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var accessToken = context.Request.Query["access_token"];
            var path = context.HttpContext.Request.Path;
            if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
            {
                context.Token = accessToken;
            }

            return Task.CompletedTask;
        }
    };
});

builder.Services.AddScoped<IAuthorizationHandler, TicketAccessHandler>();

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("CanCreateUsers", policy =>
        policy.RequireRole(Roles.SuperAdmin, Roles.ITAdmin));
    options.AddPolicy("CanManageUsers", policy =>
        policy.RequireRole(Roles.SuperAdmin, Roles.ITAdmin));
    options.AddPolicy("CanViewUsers", policy =>
        policy.RequireRole(Roles.SuperAdmin, Roles.ITAdmin, Roles.SupportManager));
    options.AddPolicy("TicketAccess", policy =>
        policy.AddRequirements(new TicketAccessRequirement()));
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        context.HttpContext.Response.ContentType = "application/problem+json";

        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status429TooManyRequests,
            Title = "Too Many Requests",
            Detail = "Rate limit exceeded. Please wait before trying again.",
            Instance = context.HttpContext.Request.Path
        };

        await context.HttpContext.Response.WriteAsync(
            JsonSerializer.Serialize(problem, new JsonSerializerOptions(JsonSerializerDefaults.Web)),
            cancellationToken);
    };

    options.AddPolicy("auth", httpContext =>
    {
        var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: ip,
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });

    options.AddPolicy("api", httpContext =>
    {
        var userKey = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? httpContext.Connection.RemoteIpAddress?.ToString()
            ?? "anonymous";

        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: userKey,
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 100,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });
});

var corsSection = builder.Configuration.GetSection("Cors:AllowedOrigins");
var allowedOrigins = corsSection.Value is { } configuredOrigins
    ? configuredOrigins.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
    : corsSection.Get<string[]>() ?? [];

if (allowedOrigins.Length == 0)
{
    throw new InvalidOperationException("Configure at least one origin in Cors:AllowedOrigins.");
}

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendPolicy", policy =>
    {
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

builder.Services.AddSignalR();

builder.Services.AddControllers(options =>
{
    options.Filters.Add<ValidationFilter>();
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "ResolveX API",
        Version = "v1"
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Paste your JWT token below.",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT"
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

var app = builder.Build();

app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseMiddleware<SecurityHeadersMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

if (!string.Equals(Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER"), "true", StringComparison.OrdinalIgnoreCase))
{
    app.UseHttpsRedirection();
}

app.UseCors("FrontendPolicy");
if (!app.Environment.IsEnvironment("Testing"))
{
    app.UseRateLimiter();
}
app.UseAuthentication();
app.UseAuthorization();
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapControllers();
app.MapHub<NotificationHub>("/hubs/notifications");
app.MapGet("/health", async (AppDbContext db, CancellationToken ct) =>
{
    var canConnect = await db.Database.CanConnectAsync(ct);
    var payload = new
    {
        status = canConnect ? "Healthy" : "Unhealthy",
        database = canConnect ? "Connected" : "Disconnected",
        utc = DateTime.UtcNow
    };

    return canConnect
        ? Results.Ok(payload)
        : Results.Json(payload, statusCode: StatusCodes.Status503ServiceUnavailable);
}).AllowAnonymous();
app.MapFallbackToFile("index.html");

if (!EF.IsDesignTime)
{
    await InitializeDatabaseAsync(app);
}

app.Run();

static async Task InitializeDatabaseAsync(WebApplication app)
{
    var autoMigrate = app.Configuration.GetValue<bool>("Database:AutoMigrate");
    if (autoMigrate)
    {
        const int maxRetries = 10;
        for (var attempt = 1; attempt <= maxRetries; attempt++)
        {
            try
            {
                await using var scope = app.Services.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                if (db.Database.IsRelational())
                {
                    const string initialMigrationId = "20261211180212_InitialCreate";
                    var applied = await db.Database.GetAppliedMigrationsAsync();
                    if (!applied.Contains(initialMigrationId) && await HasExistingSchemaAsync(db))
                    {
                        await MarkInitialMigrationAppliedAsync(db, initialMigrationId);
                    }

                    await db.Database.MigrateAsync();
                    app.Logger.LogInformation("Database migrations applied successfully.");
                }
                else
                {
                    await db.Database.EnsureCreatedAsync();
                }

                break;
            }
            catch (Exception ex)
            {
                if (attempt == maxRetries)
                {
                    app.Logger.LogCritical(ex,
                        "Database initialization failed after {MaxRetries} attempts. Check ConnectionStrings:Default, database availability, and network access.",
                        maxRetries);
                    throw;
                }

                app.Logger.LogWarning(ex,
                    "Database migration attempt {Attempt}/{MaxRetries} failed; retrying in 3 seconds.",
                    attempt,
                    maxRetries);
                await Task.Delay(TimeSpan.FromSeconds(3));
            }
        }
    }

    await DbSeeder.SeedAsync(app.Services);
}

static async Task<bool> HasExistingSchemaAsync(AppDbContext db)
{
    var connection = db.Database.GetDbConnection();
    await connection.OpenAsync();
    try
    {
        using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT COUNT(*) FROM information_schema.tables " +
            "WHERE table_schema = DATABASE() AND table_name = 'AspNetUsers'";
        return Convert.ToInt32(await command.ExecuteScalarAsync()) > 0;
    }
    finally
    {
        await connection.CloseAsync();
    }
}

static async Task MarkInitialMigrationAppliedAsync(AppDbContext db, string initialMigrationId)
{
    await db.Database.ExecuteSqlRawAsync(
        "CREATE TABLE IF NOT EXISTS __EFMigrationsHistory (" +
        "MigrationId varchar(150) NOT NULL PRIMARY KEY, " +
        "ProductVersion varchar(32) NOT NULL)");
    await db.Database.ExecuteSqlRawAsync(
        "INSERT IGNORE INTO __EFMigrationsHistory (MigrationId, ProductVersion) " +
        "VALUES ({0}, '10.0.16')",
        initialMigrationId);
}

public partial class Program { }
