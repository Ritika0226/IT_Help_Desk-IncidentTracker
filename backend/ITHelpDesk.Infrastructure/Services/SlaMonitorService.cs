using ITHelpDesk.Application.Interfaces;
using ITHelpDesk.Domain.Constants;
using ITHelpDesk.Domain.Entities;
using ITHelpDesk.Domain.Enums;
using ITHelpDesk.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ITHelpDesk.Infrastructure.Services;

public sealed class SlaMonitorService : BackgroundService
{
    private readonly IServiceScopeFactory scopes;
    private readonly IConfiguration config;
    private readonly ILogger<SlaMonitorService> log;

    public SlaMonitorService(
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration,
        ILogger<SlaMonitorService> logger)
    {
        scopes = scopeFactory;
        config = configuration;
        log = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var intervalSeconds = config.GetValue<int?>("Sla:MonitorIntervalSeconds") ?? 60;
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(Math.Clamp(intervalSeconds, 10, 300)));

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CheckSlaThresholdsAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                log.LogError(ex, "Error occurred during SLA monitoring cycle.");
            }

            try
            {
                if (!await timer.WaitForNextTickAsync(stoppingToken))
                {
                    break;
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    public async Task CheckSlaThresholdsAsync(CancellationToken ct = default)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();
        var assignmentService = scope.ServiceProvider.GetRequiredService<IAssignmentService>();

        var now = DateTime.UtcNow;
        var activeTickets = await db.Tickets
            .Include(t => t.TicketSla)
            .Include(t => t.Escalations)
            .Where(t => t.TicketSla != null
                        && t.TicketSla.PausedAtUtc == null
                        && t.Status != TicketStatus.Resolved
                        && t.Status != TicketStatus.Closed
                        && t.Status != TicketStatus.Cancelled)
            .ToListAsync(ct);

        foreach (var ticket in activeTickets)
        {
            var sla = ticket.TicketSla!;
            var totalSpan = (sla.ResolutionDeadlineUtc - ticket.CreatedAtUtc).TotalMinutes;
            if (totalSpan <= 0)
            {
                continue;
            }

            var elapsed = (now - ticket.CreatedAtUtc).TotalMinutes;
            var ratio = elapsed / totalSpan;

            if (ratio >= 0.8 && !sla.WarningSent && !sla.IsBreached)
            {
                sla.WarningSent = true;
                await db.SaveChangesAsync(ct);

                var targetId = ticket.AssignedToId;
                if (!string.IsNullOrEmpty(targetId))
                {
                    await notificationService.NotifyAsync(
                        targetId,
                        "SLA Warning (80% Elapsed)",
                        $"Ticket {ticket.TicketNumber} has reached 80% of its SLA resolution window.",
                        ticket.Id,
                        ct);
                }
                else
                {
                    await notificationService.NotifyRoleAsync(
                        Roles.SupportManager,
                        "SLA Warning on Unassigned Ticket",
                        $"Unassigned ticket {ticket.TicketNumber} has reached 80% of its SLA resolution window.",
                        ticket.Id,
                        ct);
                }
            }

            if (now >= sla.ResolutionDeadlineUtc && !sla.IsBreached)
            {
                sla.IsBreached = true;
                sla.BreachedAtUtc = now;

                var nextLevel = ticket.EscalationLevel + 1;
                ticket.EscalationLevel = nextLevel;
                ticket.UpdatedAtUtc = now;

                var managerId = await FindFirstActiveManagerIdAsync(db, ct);
                db.Escalations.Add(new Escalation
                {
                    TicketId = ticket.Id,
                    Level = nextLevel,
                    Reason = "Resolution SLA breached",
                    EscalatedFromAgentId = ticket.AssignedToId,
                    EscalatedToUserId = managerId,
                    EscalatedAtUtc = now
                });

                db.TicketHistories.Add(new TicketHistory
                {
                    TicketId = ticket.Id,
                    ChangedById = managerId ?? ticket.CreatedById,
                    Action = "SlaBreachedAndEscalated",
                    OldValue = $"EscalationLevel={nextLevel - 1}",
                    NewValue = $"EscalationLevel={nextLevel}",
                    TimestampUtc = now
                });

                await db.SaveChangesAsync(ct);

                await notificationService.NotifyRoleAsync(
                    Roles.SupportManager,
                    "SLA Breached & Escalated",
                    $"Ticket {ticket.TicketNumber} ({ticket.Priority}) breached SLA and escalated to level {nextLevel}.",
                    ticket.Id,
                    ct);

                if (string.IsNullOrEmpty(ticket.AssignedToId))
                {
                    await assignmentService.AutoAssignAsync(ticket, excludedAgentId: null, ct);
                }
            }
        }
    }

    private static async Task<string?> FindFirstActiveManagerIdAsync(AppDbContext db, CancellationToken ct)
    {
        return await (
            from u in db.Users
            join ur in db.UserRoles on u.Id equals ur.UserId
            join r in db.Roles on ur.RoleId equals r.Id
            where r.Name == Roles.SupportManager && u.IsActive
            select u.Id
        ).FirstOrDefaultAsync(ct);
    }
}
