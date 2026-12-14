using ITHelpDesk.Domain.Constants;
using ITHelpDesk.Domain.Entities;
using ITHelpDesk.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ITHelpDesk.Infrastructure.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken = default)
    {
        using var scope = serviceProvider.CreateScope();
        var services = scope.ServiceProvider;

        var db = services.GetRequiredService<AppDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var config = services.GetRequiredService<IConfiguration>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");

        await SeedRolesAsync(roleManager);
        await SeedDepartmentsAsync(db, cancellationToken);
        await SeedCategoriesAsync(db, cancellationToken);
        await SeedSlaPoliciesAsync(db, cancellationToken);
        await SeedSuperAdminAsync(db, userManager, config, logger, cancellationToken);
        await SeedKnowledgeArticlesAsync(db, cancellationToken);
    }

    private static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }
    }

    private static async Task SeedDepartmentsAsync(AppDbContext db, CancellationToken ct)
    {
        var desired = new[]
        {
            new Department { Name = "IT", Description = "Information Technology & Infrastructure" },
            new Department { Name = "HR", Description = "Human Resources & People Operations" },
            new Department { Name = "Finance", Description = "Finance, Payroll & Procurement" }
        };

        var existingNames = await db.Departments.Select(d => d.Name).ToHashSetAsync(StringComparer.OrdinalIgnoreCase, ct);
        var toAdd = desired.Where(d => !existingNames.Contains(d.Name)).ToList();

        if (toAdd.Count > 0)
        {
            db.Departments.AddRange(toAdd);
            await db.SaveChangesAsync(ct);
        }
    }

    private static async Task SeedCategoriesAsync(AppDbContext db, CancellationToken ct)
    {
        var catalog = new Dictionary<string, (string Description, string[] SubCategories)>
        {
            ["Hardware"] = ("Workstations, laptops, printers, and physical peripherals", ["Laptop / Desktop", "Printer / Scanner", "Monitor / Peripherals"]),
            ["Software"] = ("Operating systems, business applications, and internal tools", ["OS & Drivers", "Office & Productivity", "Internal Business Apps"]),
            ["Network"] = ("Connectivity, VPN, Wi-Fi, and firewall access", ["Wi-Fi / LAN", "VPN Access", "Firewall / Proxy"]),
            ["Access"] = ("User accounts, permissions, and authentication resets", ["Account Unlock", "Role / Permission Request", "MFA / SSO Reset"]),
            ["Security"] = ("Security incidents, phishing, malware, and device loss", ["Phishing / Suspicious Email", "Malware Alert", "Lost / Compromised Device"]),
            ["Email"] = ("Corporate email client, distribution lists, and delivery", ["Client Configuration", "Distribution Lists", "Mail Delivery Issue"])
        };

        var existingCategories = await db.Categories
            .Include(c => c.SubCategories)
            .ToListAsync(ct);

        var changed = false;
        foreach (var (name, meta) in catalog)
        {
            var category = existingCategories.FirstOrDefault(c => c.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
            if (category is null)
            {
                category = new Category
                {
                    Name = name,
                    Description = meta.Description,
                    SubCategories = meta.SubCategories
                        .Select(sub => new SubCategory { Name = sub })
                        .ToList()
                };
                db.Categories.Add(category);
                changed = true;
            }
            else
            {
                var existingSubs = category.SubCategories.Select(s => s.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
                foreach (var subName in meta.SubCategories.Where(s => !existingSubs.Contains(s)))
                {
                    category.SubCategories.Add(new SubCategory { Name = subName });
                    changed = true;
                }
            }
        }

        if (changed)
        {
            await db.SaveChangesAsync(ct);
        }
    }

    private static async Task SeedSlaPoliciesAsync(AppDbContext db, CancellationToken ct)
    {
        var policies = new[]
        {
            new SlaPolicy { Priority = TicketPriority.Critical, ResponseTimeMinutes = 15, ResolutionTimeMinutes = 240 },
            new SlaPolicy { Priority = TicketPriority.High, ResponseTimeMinutes = 30, ResolutionTimeMinutes = 480 },
            new SlaPolicy { Priority = TicketPriority.Medium, ResponseTimeMinutes = 120, ResolutionTimeMinutes = 1440 },
            new SlaPolicy { Priority = TicketPriority.Low, ResponseTimeMinutes = 240, ResolutionTimeMinutes = 2880 }
        };

        var existing = await db.SlaPolicies.Select(p => p.Priority).ToHashSetAsync(ct);
        var toAdd = policies.Where(p => !existing.Contains(p.Priority)).ToList();

        if (toAdd.Count > 0)
        {
            db.SlaPolicies.AddRange(toAdd);
            await db.SaveChangesAsync(ct);
        }
    }

    private static async Task SeedSuperAdminAsync(
        AppDbContext db,
        UserManager<ApplicationUser> userManager,
        IConfiguration config,
        ILogger logger,
        CancellationToken ct)
    {
        var email = config["Seed:SuperAdmin:Email"];
        var password = config["Seed:SuperAdmin:Password"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("Seed:SuperAdmin:Email or Seed:SuperAdmin:Password is not configured. Skipping SuperAdmin seeding.");
            return;
        }

        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            if (!await userManager.IsInRoleAsync(existing, Roles.SuperAdmin))
            {
                await userManager.AddToRoleAsync(existing, Roles.SuperAdmin);
            }
            return;
        }

        var itDept = await db.Departments.FirstOrDefaultAsync(d => d.Name == "IT", ct);
        var superAdmin = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = config["Seed:SuperAdmin:FullName"] ?? "System Super Admin",
            EmployeeId = config["Seed:SuperAdmin:EmployeeId"] ?? "EMP-0001",
            DepartmentId = itDept?.Id,
            IsActive = true,
            IsAvailable = false,
            CreatedAtUtc = DateTime.UtcNow
        };

        var result = await userManager.CreateAsync(superAdmin, password);
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            logger.LogError("Failed to seed SuperAdmin: {Errors}", errors);
            return;
        }

        await userManager.AddToRoleAsync(superAdmin, Roles.SuperAdmin);
        logger.LogInformation("SuperAdmin seeded successfully for {Email}.", email);
    }

    private static async Task SeedKnowledgeArticlesAsync(AppDbContext db, CancellationToken ct)
    {
        if (await db.KnowledgeArticles.AnyAsync(ct))
        {
            return;
        }

        var author = await db.Users.FirstOrDefaultAsync(ct);
        if (author is null)
        {
            return;
        }

        var networkCat = await db.Categories.FirstOrDefaultAsync(c => c.Name == "Network", ct);
        var accessCat = await db.Categories.FirstOrDefaultAsync(c => c.Name == "Access", ct);
        var emailCat = await db.Categories.FirstOrDefaultAsync(c => c.Name == "Email", ct);

        var now = DateTime.UtcNow;
        db.KnowledgeArticles.AddRange(
            new KnowledgeArticle
            {
                Title = "How to Troubleshoot Corporate VPN Connection Drops",
                Keywords = "vpn, network, disconnect, timeout, remote access",
                CategoryId = networkCat?.Id,
                AuthorId = author.Id,
                IsPublished = true,
                Content = "1. Verify local internet connectivity.\n2. Restart the VPN client and switch between Wi-Fi and wired Ethernet.\n3. Flush DNS cache (ipconfig /flushdns) and retry.\n4. If error 809 persists, open a Network ticket with screenshots.",
                CreatedAtUtc = now
            },
            new KnowledgeArticle
            {
                Title = "Account Lockout and Password Reset Guidelines",
                Keywords = "password, locked, lockout, mfa, login, reset",
                CategoryId = accessCat?.Id,
                AuthorId = author.Id,
                IsPublished = true,
                Content = "Accounts automatically lock for 15 minutes after 5 consecutive failed sign-in attempts. Wait 15 minutes or use Forgot Password on the login page. Passwords must be at least 10 characters with uppercase, lowercase, digit, and symbol.",
                CreatedAtUtc = now
            },
            new KnowledgeArticle
            {
                Title = "Fixing Outlook Sync & Mail Delivery Delays",
                Keywords = "outlook, email, mail, sync, inbox, bounce",
                CategoryId = emailCat?.Id,
                AuthorId = author.Id,
                IsPublished = true,
                Content = "1. Check Outlook Web Access to confirm whether the issue is client-specific.\n2. Clear offline OST cache or recreate the Outlook profile.\n3. Verify your mailbox quota has not reached 95%.",
                CreatedAtUtc = now
            });

        await db.SaveChangesAsync(ct);
    }
}
