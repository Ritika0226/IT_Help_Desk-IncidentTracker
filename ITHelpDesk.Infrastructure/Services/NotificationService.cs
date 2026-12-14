using ITHelpDesk.Application.DTOs.Features;
using ITHelpDesk.Application.Exceptions;
using ITHelpDesk.Application.Interfaces;
using ITHelpDesk.Domain.Entities;
using ITHelpDesk.Infrastructure.Data;
using ITHelpDesk.Infrastructure.Hubs;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ITHelpDesk.Infrastructure.Services;

public sealed class NotificationService : INotificationService
{
    private readonly AppDbContext db;
    private readonly UserManager<ApplicationUser> users;
    private readonly IHubContext<NotificationHub> hub;
    private readonly ILogger<NotificationService> log;

    public NotificationService(
        AppDbContext db,
        UserManager<ApplicationUser> userManager,
        IHubContext<NotificationHub> hubContext,
        ILogger<NotificationService> logger)
    {
        this.db = db;
        users = userManager;
        hub = hubContext;
        log = logger;
    }

    public async Task NotifyAsync(string userId, string title, string message, int? ticketId = null, CancellationToken ct = default)
    {
        var notification = new Notification
        {
            UserId = userId,
            TicketId = ticketId,
            Title = title,
            Message = message,
            IsRead = false,
            CreatedAtUtc = DateTime.UtcNow
        };

        db.Notifications.Add(notification);
        await db.SaveChangesAsync(ct);

        var dto = new NotificationDto(
            notification.Id,
            notification.TicketId,
            notification.Title,
            notification.Message,
            notification.IsRead,
            notification.CreatedAtUtc,
            notification.ReadAtUtc);

        try
        {
            await hub.Clients
                .Group($"user-{userId}")
                .SendAsync("ReceiveNotification", dto, ct);
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "SignalR push failed for user {UserId}; notification {NotificationId} persisted in DB.", userId, notification.Id);
        }
    }

    public async Task NotifyRoleAsync(string roleName, string title, string message, int? ticketId = null, CancellationToken ct = default)
    {
        var roleUsers = await users.GetUsersInRoleAsync(roleName);
        foreach (var user in roleUsers.Where(u => u.IsActive))
        {
            await NotifyAsync(user.Id, title, message, ticketId, ct);
        }
    }

    public async Task<IReadOnlyList<NotificationDto>> GetUserNotificationsAsync(
        string userId,
        bool unreadOnly = false,
        int take = 50,
        CancellationToken ct = default)
    {
        var query = db.Notifications
            .AsNoTracking()
            .Where(n => n.UserId == userId);

        if (unreadOnly)
        {
            query = query.Where(n => !n.IsRead);
        }

        return await query
            .OrderByDescending(n => n.CreatedAtUtc)
            .Take(Math.Clamp(take, 1, 200))
            .Select(n => new NotificationDto(
                n.Id,
                n.TicketId,
                n.Title,
                n.Message,
                n.IsRead,
                n.CreatedAtUtc,
                n.ReadAtUtc))
            .ToListAsync(ct);
    }

    public async Task<int> GetUnreadCountAsync(string userId, CancellationToken ct = default)
    {
        return await db.Notifications
            .CountAsync(n => n.UserId == userId && !n.IsRead, ct);
    }

    public async Task MarkAsReadAsync(string userId, int notificationId, CancellationToken ct = default)
    {
        var notification = await db.Notifications
            .FirstOrDefaultAsync(n => n.Id == notificationId && n.UserId == userId, ct)
            ?? throw new NotFoundException("Notification not found.");

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            notification.ReadAtUtc = DateTime.UtcNow;
            await db.SaveChangesAsync(ct);
        }
    }

    public async Task MarkAllAsReadAsync(string userId, CancellationToken ct = default)
    {
        var unread = await db.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ToListAsync(ct);

        if (unread.Count == 0)
        {
            return;
        }

        var now = DateTime.UtcNow;
        foreach (var n in unread)
        {
            n.IsRead = true;
            n.ReadAtUtc = now;
        }

        await db.SaveChangesAsync(ct);
    }
}
