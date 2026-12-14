using ITHelpDesk.Application.Exceptions;
using ITHelpDesk.Application.Interfaces;
using ITHelpDesk.Domain.Constants;
using ITHelpDesk.Domain.Entities;
using ITHelpDesk.Domain.Enums;
using ITHelpDesk.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;

namespace ITHelpDesk.Infrastructure.Services;

public sealed class AssignmentService : IAssignmentService
{
    private readonly AppDbContext db;
    private readonly UserManager<ApplicationUser> users;
    private readonly INotificationService notify;
    private readonly ILogger<AssignmentService> log;

    public AssignmentService(
        AppDbContext db,
        UserManager<ApplicationUser> userManager,
        INotificationService notificationService,
        ILogger<AssignmentService> logger)
    {
        this.db = db;
        users = userManager;
        notify = notificationService;
        log = logger;
    }

    public async Task<ApplicationUser?> AutoAssignAsync(Ticket ticket, string? excludedAgentId = null, CancellationToken ct = default)
    {
        await using var tx = await BeginOptionalTransactionAsync(ct);

        var agentRoleId = await db.Roles
            .Where(r => r.Name == Roles.SupportAgent)
            .Select(r => r.Id)
            .FirstOrDefaultAsync(ct);

        if (agentRoleId is null)
        {
            return null;
        }

        var eligibleAgents = await (
            from u in db.Users
            join ur in db.UserRoles on u.Id equals ur.UserId
            where ur.RoleId == agentRoleId
                  && u.IsActive
                  && u.IsAvailable
                  && (excludedAgentId == null || u.Id != excludedAgentId)
                  && u.AgentSkills.Any(s => s.CategoryId == ticket.CategoryId)
            select u
        ).ToListAsync(ct);

        if (eligibleAgents.Count == 0)
        {
            ticket.AssignedToId = null;
            ticket.Status = TicketStatus.Open;
            ticket.UpdatedAtUtc = DateTime.UtcNow;

            await db.SaveChangesAsync(ct);
            if (tx is not null) await tx.CommitAsync(ct);

            await notify.NotifyRoleAsync(
                Roles.SupportManager,
                "Unassigned Ticket in Queue",
                $"Ticket {ticket.TicketNumber} ({ticket.Title}) has no available matching agent.",
                ticket.Id,
                ct);

            return null;
        }

        var candidateIds = eligibleAgents.Select(a => a.Id).ToList();
        var activeWorkloads = await db.Tickets
            .AsNoTracking()
            .Where(t => t.AssignedToId != null
                        && candidateIds.Contains(t.AssignedToId)
                        && (t.Status == TicketStatus.Assigned || t.Status == TicketStatus.InProgress || t.Status == TicketStatus.Pending))
            .GroupBy(t => t.AssignedToId!)
            .Select(g => new { AgentId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.AgentId, x => x.Count, ct);

        var chosen = eligibleAgents
            .OrderBy(a => activeWorkloads.GetValueOrDefault(a.Id, 0))
            .ThenBy(a => a.LastAssignedAtUtc ?? DateTime.MinValue)
            .ThenBy(a => a.Id, StringComparer.Ordinal)
            .First();

        await ApplyAssignmentAsync(ticket, chosen, assignedById: null, notes: "Auto-assigned by workload and skill", ct);

        if (tx is not null) await tx.CommitAsync(ct);

        await notify.NotifyAsync(
            chosen.Id,
            "New Ticket Assigned",
            $"Ticket {ticket.TicketNumber}: {ticket.Title} has been auto-assigned to you.",
            ticket.Id,
            ct);

        log.LogInformation("Ticket {TicketNumber} auto-assigned to agent {AgentId}.", ticket.TicketNumber, chosen.Id);
        return chosen;
    }

    public async Task AssignManuallyAsync(int ticketId, string agentId, string actorUserId, string? notes, CancellationToken ct = default)
    {
        var ticket = await db.Tickets.FirstOrDefaultAsync(t => t.Id == ticketId, ct)
            ?? throw new NotFoundException("Ticket not found.");

        if (ticket.Status is TicketStatus.Closed or TicketStatus.Cancelled)
        {
            throw new BadRequestException("Cannot assign a closed or cancelled ticket.");
        }

        var agent = await users.FindByIdAsync(agentId)
            ?? throw new NotFoundException("Target agent not found.");

        if (!agent.IsActive || !await users.IsInRoleAsync(agent, Roles.SupportAgent))
        {
            throw new BadRequestException("Target user must be an active SupportAgent.");
        }

        await using var tx = await BeginOptionalTransactionAsync(ct);
        await ApplyAssignmentAsync(ticket, agent, actorUserId, notes ?? "Manually assigned", ct);
        if (tx is not null) await tx.CommitAsync(ct);

        await notify.NotifyAsync(
            agent.Id,
            "Ticket Assigned",
            $"Ticket {ticket.TicketNumber}: {ticket.Title} was assigned to you.",
            ticket.Id,
            ct);
    }

    public async Task TransferAsync(int ticketId, string fromAgentId, string targetAgentId, string? notes, CancellationToken ct = default)
    {
        if (fromAgentId == targetAgentId)
        {
            throw new BadRequestException("Cannot transfer a ticket to yourself.");
        }

        var ticket = await db.Tickets.FirstOrDefaultAsync(t => t.Id == ticketId, ct)
            ?? throw new NotFoundException("Ticket not found.");

        if (ticket.AssignedToId != fromAgentId)
        {
            throw new ForbiddenException("Only the currently assigned agent can transfer this ticket.");
        }

        if (ticket.Status is TicketStatus.Closed or TicketStatus.Cancelled or TicketStatus.Resolved)
        {
            throw new BadRequestException("Cannot transfer a resolved, closed, or cancelled ticket.");
        }

        var targetAgent = await users.FindByIdAsync(targetAgentId)
            ?? throw new NotFoundException("Target agent not found.");

        if (!targetAgent.IsActive || !await users.IsInRoleAsync(targetAgent, Roles.SupportAgent))
        {
            throw new BadRequestException("Target user must be an active SupportAgent.");
        }

        await using var tx = await BeginOptionalTransactionAsync(ct);
        await ApplyAssignmentAsync(ticket, targetAgent, fromAgentId, notes ?? "Transferred between agents", ct);
        if (tx is not null) await tx.CommitAsync(ct);

        await notify.NotifyAsync(
            targetAgent.Id,
            "Ticket Transferred to You",
            $"Ticket {ticket.TicketNumber}: {ticket.Title} has been transferred to you.",
            ticket.Id,
            ct);
    }

    public async Task AcceptAssignmentAsync(int ticketId, string agentId, CancellationToken ct = default)
    {
        var ticket = await db.Tickets
            .Include(t => t.TicketSla)
            .FirstOrDefaultAsync(t => t.Id == ticketId, ct)
            ?? throw new NotFoundException("Ticket not found.");

        if (ticket.AssignedToId != agentId)
        {
            throw new ForbiddenException("Only the assigned agent can accept this ticket.");
        }

        if (ticket.Status != TicketStatus.Assigned)
        {
            throw new BadRequestException("Only tickets in 'Assigned' status can be accepted.");
        }

        var now = DateTime.UtcNow;
        var oldStatus = ticket.Status.ToString();
        ticket.Status = TicketStatus.InProgress;
        ticket.UpdatedAtUtc = now;

        if (ticket.TicketSla is not null && ticket.TicketSla.FirstResponseAtUtc is null)
        {
            ticket.TicketSla.FirstResponseAtUtc = now;
        }

        db.TicketHistories.Add(new TicketHistory
        {
            TicketId = ticket.Id,
            ChangedById = agentId,
            Action = "StatusChanged",
            OldValue = oldStatus,
            NewValue = TicketStatus.InProgress.ToString(),
            TimestampUtc = now
        });

        await db.SaveChangesAsync(ct);

        await notify.NotifyAsync(
            ticket.CreatedById,
            "Ticket In Progress",
            $"Your ticket {ticket.TicketNumber} has been accepted and is now in progress.",
            ticket.Id,
            ct);
    }

    public async Task RejectAssignmentAsync(int ticketId, string agentId, string? reason, CancellationToken ct = default)
    {
        var ticket = await db.Tickets.FirstOrDefaultAsync(t => t.Id == ticketId, ct)
            ?? throw new NotFoundException("Ticket not found.");

        if (ticket.AssignedToId != agentId)
        {
            throw new ForbiddenException("Only the assigned agent can reject this ticket.");
        }

        if (ticket.Status != TicketStatus.Assigned)
        {
            throw new BadRequestException("Only tickets in 'Assigned' status can be rejected.");
        }

        var now = DateTime.UtcNow;
        var currentAssignments = await db.TicketAssignments
            .Where(a => a.TicketId == ticket.Id && a.IsCurrent)
            .ToListAsync(ct);

        foreach (var current in currentAssignments)
        {
            current.IsCurrent = false;
            current.UnassignedAtUtc = now;
        }

        ticket.AssignedToId = null;
        ticket.Status = TicketStatus.Open;
        ticket.UpdatedAtUtc = now;

        db.TicketHistories.Add(new TicketHistory
        {
            TicketId = ticket.Id,
            ChangedById = agentId,
            Action = "AssignmentRejected",
            OldValue = agentId,
            NewValue = string.IsNullOrWhiteSpace(reason) ? "Rejected by agent" : reason.Trim(),
            TimestampUtc = now
        });

        await db.SaveChangesAsync(ct);

        await AutoAssignAsync(ticket, excludedAgentId: agentId, ct);
    }

    private async Task ApplyAssignmentAsync(
        Ticket ticket,
        ApplicationUser agent,
        string? assignedById,
        string? notes,
        CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var oldAssignee = ticket.AssignedToId;

        var existingCurrent = await db.TicketAssignments
            .Where(a => a.TicketId == ticket.Id && a.IsCurrent)
            .ToListAsync(ct);

        foreach (var prev in existingCurrent)
        {
            prev.IsCurrent = false;
            prev.UnassignedAtUtc = now;
        }

        db.TicketAssignments.Add(new TicketAssignment
        {
            TicketId = ticket.Id,
            AgentId = agent.Id,
            AssignedById = assignedById,
            IsCurrent = true,
            AssignedAtUtc = now,
            Notes = notes
        });

        ticket.AssignedToId = agent.Id;
        if (ticket.Status is TicketStatus.Open or TicketStatus.Reopened)
        {
            ticket.Status = TicketStatus.Assigned;
        }
        ticket.UpdatedAtUtc = now;
        agent.LastAssignedAtUtc = now;

        db.TicketHistories.Add(new TicketHistory
        {
            TicketId = ticket.Id,
            ChangedById = assignedById ?? ticket.CreatedById,
            Action = "Assigned",
            OldValue = oldAssignee,
            NewValue = $"{agent.FullName} ({agent.Id})",
            TimestampUtc = now
        });

        await db.SaveChangesAsync(ct);
    }

    private async Task<IDbContextTransaction?> BeginOptionalTransactionAsync(CancellationToken ct)
    {
        return db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(ct)
            : null;
    }
}
