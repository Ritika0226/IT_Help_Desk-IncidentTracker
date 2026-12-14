using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ITHelpDesk.Application.DTOs.Auth;
using ITHelpDesk.Application.DTOs.Tickets;
using ITHelpDesk.Domain.Entities;
using ITHelpDesk.Domain.Enums;
using ITHelpDesk.Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ITHelpDesk.Tests;

public class ApiIntegrationTests : IClassFixture<ApiIntegrationTests.CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory factory;

    public ApiIntegrationTests(CustomWebApplicationFactory factory)
    {
        this.factory = factory;
    }

    [Fact]
    public async Task Register_WithInjectedRolePayload_AlwaysCreatesEmployeeAndCannotAccessAdminApi()
    {
        var client = factory.CreateClient();
        var email = $"emp_{Guid.NewGuid():N}@company.com";

        var payload = new
        {
            fullName = "Test Employee",
            email,
            password = "StrongPass!2026",
            employeeId = "EMP-1001",
            role = "SuperAdmin"
        };

        var registerResp = await client.PostAsJsonAsync("/api/auth/register", payload);
        Assert.Equal(HttpStatusCode.OK, registerResp.StatusCode);

        await ConfirmEmailDirectAsync(email);

        var loginResp = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "StrongPass!2026"));
        Assert.Equal(HttpStatusCode.OK, loginResp.StatusCode);

        var auth = await loginResp.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(auth);
        Assert.Contains("Employee", auth!.Roles);
        Assert.DoesNotContain("SuperAdmin", auth.Roles);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        var adminResp = await client.GetAsync("/api/dashboard/admin");
        Assert.Equal(HttpStatusCode.Forbidden, adminResp.StatusCode);
    }

    [Fact]
    public async Task Idor_EmployeeBCannotAccessEmployeeATicketById()
    {
        var tokenA = await RegisterConfirmAndLoginAsync("empA");
        var tokenB = await RegisterConfirmAndLoginAsync("empB");

        var clientA = factory.CreateClient();
        clientA.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenA);

        var categoryId = await GetFirstCategoryIdAsync();
        var createResp = await clientA.PostAsJsonAsync("/api/tickets", new CreateTicketRequest(
            "Laptop WiFi failing",
            "Cannot connect to corporate WiFi since morning",
            TicketPriority.High,
            categoryId,
            null,
            null));

        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var created = await createResp.Content.ReadFromJsonAsync<TicketDetailDto>();
        Assert.NotNull(created);

        var clientB = factory.CreateClient();
        clientB.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenB);

        var idorResp = await clientB.GetAsync($"/api/tickets/{created!.Id}");
        Assert.Equal(HttpStatusCode.NotFound, idorResp.StatusCode);
    }

    [Fact]
    public async Task UploadMaliciousExecutable_ReturnsBadRequest()
    {
        var token = await RegisterConfirmAndLoginAsync("uploader");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var categoryId = await GetFirstCategoryIdAsync();
        var createResp = await client.PostAsJsonAsync("/api/tickets", new CreateTicketRequest(
            "Printer issue",
            "Printer not responding on floor 3",
            TicketPriority.Low,
            categoryId,
            null,
            null));

        var ticket = await createResp.Content.ReadFromJsonAsync<TicketDetailDto>();
        Assert.NotNull(ticket);

        using var form = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent([0x4D, 0x5A, 0x90, 0x00]);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(fileContent, "file", "payload.exe");

        var uploadResp = await client.PostAsync($"/api/tickets/{ticket!.Id}/attachments", form);
        Assert.Equal(HttpStatusCode.BadRequest, uploadResp.StatusCode);
    }

    [Fact]
    public async Task Login_FiveFailedAttempts_LocksOutAccount()
    {
        var email = $"lock_{Guid.NewGuid():N}@company.com";
        var client = factory.CreateClient();

        await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(
            "Lockout User", email, "StrongPass!2026", "EMP-LOCK", null));
        await ConfirmEmailDirectAsync(email);

        for (var i = 0; i < 5; i++)
        {
            var resp = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "WrongPass!9999"));
            Assert.True(resp.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Locked);
        }

        var lockedResp = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "StrongPass!2026"));
        Assert.Equal((HttpStatusCode)423, lockedResp.StatusCode);
    }

    private async Task<string> RegisterConfirmAndLoginAsync(string prefix)
    {
        var client = factory.CreateClient();
        var email = $"{prefix}_{Guid.NewGuid():N}@company.com";

        await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(
            $"{prefix} User", email, "StrongPass!2026", $"EMP-{prefix}", null));
        await ConfirmEmailDirectAsync(email);

        var loginResp = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "StrongPass!2026"));
        var auth = await loginResp.Content.ReadFromJsonAsync<AuthResponse>();
        return auth!.AccessToken;
    }

    private async Task ConfirmEmailDirectAsync(string email)
    {
        using var scope = factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByEmailAsync(email);
        if (user is not null)
        {
            var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
            await userManager.ConfirmEmailAsync(user, token);
        }
    }

    private async Task<int> GetFirstCategoryIdAsync()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.Categories.Select(c => c.Id).FirstAsync();
    }

    public sealed class CustomWebApplicationFactory : WebApplicationFactory<Program>
    {
        private SqliteConnection? _connection;

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:Default", "Server=localhost;Database=TestDb;");
            builder.UseSetting("Jwt:Key", "IntegrationTestSigningKey_AtLeast32CharsLong!");
            builder.UseSetting("Jwt:Issuer", "ITHelpDesk.API");
            builder.UseSetting("Jwt:Audience", "ITHelpDesk.Client");
            builder.UseSetting("Seed:SuperAdmin:Email", "superadmin@company.com");
            builder.UseSetting("Seed:SuperAdmin:Password", "SuperAdmin!Pass2026");
            builder.UseSetting("Database:AutoMigrate", "false");
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:Default"] = "Server=localhost;Database=TestDb;",
                    ["Jwt:Key"] = "IntegrationTestSigningKey_AtLeast32CharsLong!",
                    ["Jwt:Issuer"] = "ITHelpDesk.API",
                    ["Jwt:Audience"] = "ITHelpDesk.Client",
                    ["Seed:SuperAdmin:Email"] = "superadmin@company.com",
                    ["Seed:SuperAdmin:Password"] = "SuperAdmin!Pass2026",
                    ["Database:AutoMigrate"] = "false"
                });
            });

            builder.ConfigureServices(services =>
            {
                var descriptorsToRemove = services
                    .Where(d => d.ServiceType == typeof(DbContextOptions<AppDbContext>) ||
                                d.ServiceType == typeof(IDbContextOptionsConfiguration<AppDbContext>))
                    .ToList();
                foreach (var d in descriptorsToRemove)
                {
                    services.Remove(d);
                }

                _connection = new SqliteConnection("DataSource=:memory:");
                _connection.Open();

                services.AddDbContext<AppDbContext>(options => options.UseSqlite(_connection));

                var sp = services.BuildServiceProvider();
                using var scope = sp.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                db.Database.EnsureCreated();
            });
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            _connection?.Dispose();
        }
    }
}
