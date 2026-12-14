using ITHelpDesk.Application.Exceptions;
using ITHelpDesk.Domain.Constants;
using ITHelpDesk.Domain.Entities;
using ITHelpDesk.Domain.Enums;
using ITHelpDesk.Infrastructure.Services;

namespace ITHelpDesk.Tests;

public class TicketWorkflowTests
{
    private readonly TicketWorkflowService _sut = new();

    [Fact]
    public void EnsureValidTransition_AssignedAgentMovesToInProgress_Succeeds()
    {
        var ticket = new Ticket { Id = 1, CreatedById = "emp-1", AssignedToId = "agent-1", Status = TicketStatus.Assigned };

        var ex = Record.Exception(() =>
            _sut.EnsureValidTransition(TicketStatus.Assigned, TicketStatus.InProgress, [Roles.SupportAgent], ticket, "agent-1"));

        Assert.Null(ex);
    }

    [Fact]
    public void EnsureValidTransition_AssignedAgentResolvesTicket_Succeeds()
    {
        var ticket = new Ticket
        {
            Id = 1,
            CreatedById = "emp-1",
            AssignedToId = "agent-1",
            Status = TicketStatus.Assigned
        };

        var ex = Record.Exception(() =>
            _sut.EnsureValidTransition(TicketStatus.Assigned, TicketStatus.Resolved, [Roles.SupportAgent], ticket, "agent-1"));

        Assert.Null(ex);
    }

    [Fact]
    public void EnsureValidTransition_InProgressAgentResolvesTicket_Succeeds()
    {
        var ticket = new Ticket
        {
            Id = 1,
            CreatedById = "emp-1",
            AssignedToId = "agent-1",
            Status = TicketStatus.InProgress
        };

        var ex = Record.Exception(() =>
            _sut.EnsureValidTransition(TicketStatus.InProgress, TicketStatus.Resolved, [Roles.SupportAgent], ticket, "agent-1"));

        Assert.Null(ex);
    }

    [Fact]
    public void EnsureValidTransition_PendingAgentResumesWork_Succeeds()
    {
        var ticket = new Ticket
        {
            Id = 1,
            CreatedById = "emp-1",
            AssignedToId = "agent-1",
            Status = TicketStatus.Pending
        };

        var ex = Record.Exception(() =>
            _sut.EnsureValidTransition(TicketStatus.Pending, TicketStatus.InProgress, [Roles.SupportAgent], ticket, "agent-1"));

        Assert.Null(ex);
    }

    [Fact]
    public void EnsureValidTransition_InvalidJumpOpenToResolved_ThrowsBadRequest()
    {
        var ticket = new Ticket { Id = 1, CreatedById = "emp-1", Status = TicketStatus.Open };

        Assert.Throws<BadRequestException>(() =>
            _sut.EnsureValidTransition(TicketStatus.Open, TicketStatus.Resolved, [Roles.SupportManager], ticket, "mgr-1"));
    }

    [Fact]
    public void EnsureValidTransition_EmployeeTriesToResolveOwnTicket_ThrowsForbidden()
    {
        var ticket = new Ticket { Id = 1, CreatedById = "emp-1", Status = TicketStatus.InProgress };

        Assert.Throws<ForbiddenException>(() =>
            _sut.EnsureValidTransition(TicketStatus.InProgress, TicketStatus.Resolved, [Roles.Employee], ticket, "emp-1"));
    }

    [Fact]
    public void EnsureValidTransition_ClosedMoreThan7DaysAgo_ThrowsBadRequestOnReopen()
    {
        var ticket = new Ticket
        {
            Id = 1,
            CreatedById = "emp-1",
            Status = TicketStatus.Closed,
            ClosedAtUtc = DateTime.UtcNow.AddDays(-10)
        };

        Assert.Throws<BadRequestException>(() =>
            _sut.EnsureValidTransition(TicketStatus.Closed, TicketStatus.Reopened, [Roles.Employee], ticket, "emp-1"));
    }

    [Fact]
    public void EnsureValidTransition_ClosedWithinWindow_CreatorCanReopen()
    {
        var ticket = new Ticket
        {
            Id = 1,
            CreatedById = "emp-1",
            Status = TicketStatus.Closed,
            ClosedAtUtc = DateTime.UtcNow.AddDays(-2)
        };

        var ex = Record.Exception(() =>
            _sut.EnsureValidTransition(TicketStatus.Closed, TicketStatus.Reopened, [Roles.Employee], ticket, "emp-1"));

        Assert.Null(ex);
    }
}
