using ITHelpDesk.Application.Exceptions;
using ITHelpDesk.Application.Interfaces;
using ITHelpDesk.Domain.Constants;
using ITHelpDesk.Domain.Entities;
using ITHelpDesk.Domain.Enums;

namespace ITHelpDesk.Infrastructure.Services;

public sealed class TicketWorkflowService : ITicketWorkflowService
{
    private const int ClosedReopenWindowDays = 7;

    private static readonly Dictionary<TicketStatus, TicketStatus[]> AllowedTransitions = new()
    {
        [TicketStatus.Open] = [TicketStatus.Assigned, TicketStatus.Cancelled],
        [TicketStatus.Assigned] = [TicketStatus.InProgress, TicketStatus.Resolved, TicketStatus.Open],
        [TicketStatus.InProgress] = [TicketStatus.Pending, TicketStatus.Resolved],
        [TicketStatus.Pending] = [TicketStatus.InProgress],
        [TicketStatus.Resolved] = [TicketStatus.Closed, TicketStatus.Reopened],
        [TicketStatus.Closed] = [TicketStatus.Reopened],
        [TicketStatus.Reopened] = [TicketStatus.Assigned, TicketStatus.InProgress, TicketStatus.Cancelled],
        [TicketStatus.Cancelled] = []
    };

    public bool CanTransition(TicketStatus from, TicketStatus to, IReadOnlyList<string> userRoles, Ticket ticket, string userId)
    {
        if (!AllowedTransitions.TryGetValue(from, out var nextStates) || !nextStates.Contains(to))
        {
            return false;
        }

        if (from == TicketStatus.Closed && to == TicketStatus.Reopened)
        {
            if (ticket.ClosedAtUtc.HasValue &&
                DateTime.UtcNow - ticket.ClosedAtUtc.Value > TimeSpan.FromDays(ClosedReopenWindowDays))
            {
                return false;
            }
        }

        var isAdminOrManager = userRoles.Any(r => r is Roles.SuperAdmin or Roles.ITAdmin or Roles.SupportManager);
        var isAssignedAgent = userRoles.Contains(Roles.SupportAgent) && ticket.AssignedToId == userId;
        var isCreator = ticket.CreatedById == userId;

        return (from, to) switch
        {
            (TicketStatus.Open, TicketStatus.Cancelled) => isCreator || isAdminOrManager,
            (TicketStatus.Reopened, TicketStatus.Cancelled) => isCreator || isAdminOrManager,
            (TicketStatus.Open, TicketStatus.Assigned) => isAdminOrManager,
            (TicketStatus.Reopened, TicketStatus.Assigned) => isAdminOrManager,
            (TicketStatus.Assigned, TicketStatus.InProgress) => isAssignedAgent || isAdminOrManager,
            (TicketStatus.Assigned, TicketStatus.Resolved) => isAssignedAgent || isAdminOrManager,
            (TicketStatus.Reopened, TicketStatus.InProgress) => isAssignedAgent || isAdminOrManager,
            (TicketStatus.Assigned, TicketStatus.Open) => isAssignedAgent || isAdminOrManager,
            (TicketStatus.InProgress, TicketStatus.Pending) => isAssignedAgent || isAdminOrManager,
            (TicketStatus.InProgress, TicketStatus.Resolved) => isAssignedAgent || isAdminOrManager,
            (TicketStatus.Pending, TicketStatus.InProgress) => isAssignedAgent || isAdminOrManager,
            (TicketStatus.Resolved, TicketStatus.Closed) => isCreator || isAdminOrManager,
            (TicketStatus.Resolved, TicketStatus.Reopened) => isCreator || isAdminOrManager,
            (TicketStatus.Closed, TicketStatus.Reopened) => isCreator || isAdminOrManager,
            _ => false
        };
    }

    public void EnsureValidTransition(TicketStatus from, TicketStatus to, IReadOnlyList<string> userRoles, Ticket ticket, string userId)
    {
        if (!AllowedTransitions.TryGetValue(from, out var nextStates) || !nextStates.Contains(to))
        {
            throw new BadRequestException($"Status transition from '{from}' to '{to}' is not allowed.");
        }

        if (from == TicketStatus.Closed && to == TicketStatus.Reopened &&
            ticket.ClosedAtUtc.HasValue &&
            DateTime.UtcNow - ticket.ClosedAtUtc.Value > TimeSpan.FromDays(ClosedReopenWindowDays))
        {
            throw new BadRequestException($"Closed tickets can only be reopened within {ClosedReopenWindowDays} days of closing.");
        }

        if (!CanTransition(from, to, userRoles, ticket, userId))
        {
            throw new ForbiddenException($"You do not have permission to transition this ticket from '{from}' to '{to}'.");
        }
    }
}
