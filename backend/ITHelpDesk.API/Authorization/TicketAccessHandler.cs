using System.Security.Claims;
using ITHelpDesk.Domain.Constants;
using ITHelpDesk.Domain.Entities;
using ITHelpDesk.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace ITHelpDesk.API.Authorization;

public sealed class TicketAccessRequirement : IAuthorizationRequirement;

public sealed class TicketAccessHandler : AuthorizationHandler<TicketAccessRequirement, Ticket>
{
    private readonly AppDbContext db;

    public TicketAccessHandler(AppDbContext db)
    {
        this.db = db;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        TicketAccessRequirement requirement,
        Ticket resource)
    {
        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return;
        }

        if (context.User.IsInRole(Roles.SuperAdmin) ||
            context.User.IsInRole(Roles.ITAdmin) ||
            context.User.IsInRole(Roles.SupportManager))
        {
            context.Succeed(requirement);
            return;
        }

        if (context.User.IsInRole(Roles.SupportAgent))
        {
            if (resource.AssignedToId == userId || resource.CreatedById == userId)
            {
                context.Succeed(requirement);
                return;
            }

            var hasCategorySkill = await db.AgentSkills
                .AsNoTracking()
                .AnyAsync(s => s.AgentId == userId && s.CategoryId == resource.CategoryId);

            if (hasCategorySkill)
            {
                context.Succeed(requirement);
                return;
            }

            if (resource.DepartmentId.HasValue)
            {
                var sameTeam = await db.Users
                    .AsNoTracking()
                    .AnyAsync(u => u.Id == userId && u.DepartmentId == resource.DepartmentId);

                if (sameTeam)
                {
                    context.Succeed(requirement);
                    return;
                }
            }
        }

        if (resource.CreatedById == userId)
        {
            context.Succeed(requirement);
        }
    }
}
