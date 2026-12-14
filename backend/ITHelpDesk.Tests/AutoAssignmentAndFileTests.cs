using ITHelpDesk.Application.DTOs.Features;
using ITHelpDesk.Application.Exceptions;
using ITHelpDesk.Application.Interfaces;
using ITHelpDesk.Domain.Constants;
using ITHelpDesk.Domain.Entities;
using ITHelpDesk.Domain.Enums;
using ITHelpDesk.Infrastructure.Data;
using ITHelpDesk.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace ITHelpDesk.Tests;

public class AutoAssignmentAndFileTests : IDisposable
{
    private readonly AppDbContext db;
    private readonly UserManager<ApplicationUser> users;
    private readonly RoleManager<IdentityRole> roles;
    private readonly FakeNotificationService notify = new();
    private readonly AssignmentService assign;

    public AutoAssignmentAndFileTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        db = new AppDbContext(options);

        roles = new RoleManager<IdentityRole>(
            new RoleStore<IdentityRole>(db),
            [new RoleValidator<IdentityRole>()],
            new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            NullLogger<RoleManager<IdentityRole>>.Instance);

        users = new UserManager<ApplicationUser>(
            new UserStore<ApplicationUser>(db),
            Options.Create(new IdentityOptions()),
            new PasswordHasher<ApplicationUser>(),
            [new UserValidator<ApplicationUser>()],
            [new PasswordValidator<ApplicationUser>()],
            new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            null!,
            NullLogger<UserManager<ApplicationUser>>.Instance);

        foreach (var role in Roles.All)
        {
            roles.CreateAsync(new IdentityRole(role)).GetAwaiter().GetResult();
        }

        assign = new AssignmentService(db, users, notify, NullLogger<AssignmentService>.Instance);
    }

    [Fact]
    public async Task AutoAssignAsync_SelectsLowestWorkloadSkilledAvailableAgent()
    {
        var cat = new Category { Name = "Network" };
        db.Categories.Add(cat);
        await db.SaveChangesAsync();

        var busyAgent = CreateAgent("busy@company.com", "Busy Agent", isAvailable: true, lastAssigned: DateTime.UtcNow.AddHours(-3));
        var freeAgent = CreateAgent("free@company.com", "Free Agent", isAvailable: true, lastAssigned: DateTime.UtcNow.AddHours(-1));
        var unavailableAgent = CreateAgent("off@company.com", "Off Agent", isAvailable: false, lastAssigned: null);

        foreach (var a in new[] { busyAgent, freeAgent, unavailableAgent })
        {
            await users.CreateAsync(a, "StrongPass!2026");
            await users.AddToRoleAsync(a, Roles.SupportAgent);
            db.AgentSkills.Add(new AgentSkill { AgentId = a.Id, CategoryId = cat.Id });
        }

        // Give busyAgent 2 active tickets
        db.Tickets.AddRange(
            new Ticket { TicketNumber = "INC-2026-0001", Title = "T1", Description = "D", CategoryId = cat.Id, CreatedById = busyAgent.Id, AssignedToId = busyAgent.Id, Status = TicketStatus.InProgress },
            new Ticket { TicketNumber = "INC-2026-0002", Title = "T2", Description = "D", CategoryId = cat.Id, CreatedById = busyAgent.Id, AssignedToId = busyAgent.Id, Status = TicketStatus.Assigned });

        var targetTicket = new Ticket
        {
            TicketNumber = "INC-2026-0003",
            Title = "VPN down",
            Description = "Cannot connect to VPN",
            CategoryId = cat.Id,
            CreatedById = busyAgent.Id,
            Status = TicketStatus.Open
        };
        db.Tickets.Add(targetTicket);
        await db.SaveChangesAsync();

        var assigned = await assign.AutoAssignAsync(targetTicket);

        Assert.NotNull(assigned);
        Assert.Equal(freeAgent.Id, assigned!.Id);
        Assert.Equal(TicketStatus.Assigned, targetTicket.Status);
    }

    [Fact]
    public async Task AutoAssignAsync_NoMatchingAgent_LeavesTicketOpenAndNotifiesManager()
    {
        var cat = new Category { Name = "Security" };
        db.Categories.Add(cat);
        await db.SaveChangesAsync();

        var creator = CreateAgent("emp@company.com", "Emp", isAvailable: false, lastAssigned: null);
        await users.CreateAsync(creator, "StrongPass!2026");
        await users.AddToRoleAsync(creator, Roles.Employee);

        var ticket = new Ticket
        {
            TicketNumber = "INC-2026-0010",
            Title = "Phishing email",
            Description = "Suspicious link",
            CategoryId = cat.Id,
            CreatedById = creator.Id,
            Status = TicketStatus.Open
        };
        db.Tickets.Add(ticket);
        await db.SaveChangesAsync();

        var assigned = await assign.AutoAssignAsync(ticket);

        Assert.Null(assigned);
        Assert.Equal(TicketStatus.Open, ticket.Status);
        Assert.Contains(notify.RoleNotifications, n => n.Role == Roles.SupportManager);
    }

    [Theory]
    [InlineData("malware.exe", "application/octet-stream")]
    [InlineData("script.js", "application/javascript")]
    [InlineData("run.bat", "text/plain")]
    [InlineData("hack.ps1", "text/plain")]
    public void FileValidationHelper_RejectsDangerousExtensions(string fileName, string contentType)
    {
        byte[] bytes = [0x4D, 0x5A, 0x90, 0x00];
        Assert.Throws<BadRequestException>(() =>
            FileValidationHelper.Validate(fileName, contentType, bytes.Length, bytes));
    }

    [Fact]
    public void FileValidationHelper_RejectsFakeMimeMagicBytes()
    {
        byte[] exeBytes = [0x4D, 0x5A, 0x90, 0x00]; // MZ header disguised as PDF
        Assert.Throws<BadRequestException>(() =>
            FileValidationHelper.Validate("report.pdf", "application/pdf", exeBytes.Length, exeBytes));
    }

    [Fact]
    public void FileValidationHelper_AcceptsValidPng()
    {
        byte[] pngHeader = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        var ex = Record.Exception(() =>
            FileValidationHelper.Validate("screenshot.png", "image/png", pngHeader.Length, pngHeader));

        Assert.Null(ex);
    }

    private static ApplicationUser CreateAgent(string email, string name, bool isAvailable, DateTime? lastAssigned) => new()
    {
        UserName = email,
        Email = email,
        FullName = name,
        EmployeeId = $"EMP-{Guid.NewGuid().ToString()[..4]}",
        IsActive = true,
        IsAvailable = isAvailable,
        EmailConfirmed = true,
        LastAssignedAtUtc = lastAssigned
    };

    public void Dispose()
    {
        users.Dispose();
        roles.Dispose();
        db.Dispose();
    }

    private sealed class FakeNotificationService : INotificationService
    {
        public List<(string UserId, string Title, string Message)> UserNotifications { get; } = [];
        public List<(string Role, string Title, string Message)> RoleNotifications { get; } = [];

        public Task NotifyAsync(string userId, string title, string message, int? ticketId = null, CancellationToken ct = default)
        {
            UserNotifications.Add((userId, title, message));
            return Task.CompletedTask;
        }

        public Task NotifyRoleAsync(string roleName, string title, string message, int? ticketId = null, CancellationToken ct = default)
        {
            RoleNotifications.Add((roleName, title, message));
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<NotificationDto>> GetUserNotificationsAsync(string userId, bool unreadOnly = false, int take = 50, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<NotificationDto>>([]);

        public Task<int> GetUnreadCountAsync(string userId, CancellationToken ct = default) => Task.FromResult(0);
        public Task MarkAsReadAsync(string userId, int notificationId, CancellationToken ct = default) => Task.CompletedTask;
        public Task MarkAllAsReadAsync(string userId, CancellationToken ct = default) => Task.CompletedTask;
    }
}
