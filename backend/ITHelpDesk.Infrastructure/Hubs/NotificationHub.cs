using System.Security.Claims;
using ITHelpDesk.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace ITHelpDesk.Infrastructure.Hubs;

[Authorize]
public sealed class NotificationHub : Hub
{
    private readonly AppDbContext db;
    private readonly IAuthorizationService access;

    public NotificationHub(AppDbContext db, IAuthorizationService authorizationService)
    {
        this.db = db;
        access = authorizationService;
    }

    public override async Task OnConnectedAsync()
    {
        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!string.IsNullOrEmpty(userId))
        {
            // Group membership is always derived from server-verified JWT claims, never client parameters.
            await Groups.AddToGroupAsync(Context.ConnectionId, $"user-{userId}");
        }

        await base.OnConnectedAsync();
    }

    public async Task JoinTicketGroup(int ticketId)
    {
        if (Context.User is null)
        {
            throw new HubException("Unauthorized.");
        }

        var ticket = await db.Tickets
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == ticketId);

        if (ticket is null)
        {
            throw new HubException("Ticket not found.");
        }

        var auth = await access.AuthorizeAsync(Context.User, ticket, "TicketAccess");
        if (!auth.Succeeded)
        {
            throw new HubException("Forbidden.");
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, $"ticket-{ticketId}");
    }

    public async Task LeaveTicketGroup(int ticketId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"ticket-{ticketId}");
    }
}
