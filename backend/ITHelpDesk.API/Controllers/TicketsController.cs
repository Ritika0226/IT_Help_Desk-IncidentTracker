using System.Security.Claims;
using ITHelpDesk.Application.DTOs.Common;
using ITHelpDesk.Application.DTOs.Tickets;
using ITHelpDesk.Application.Interfaces;
using ITHelpDesk.Domain.Constants;
using ITHelpDesk.Domain.Entities;
using ITHelpDesk.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace ITHelpDesk.API.Controllers;

[ApiController]
[Route("api/tickets")]
[Authorize]
[EnableRateLimiting("api")]
public sealed class TicketsController : ControllerBase
{
    private readonly ITicketService tickets;
    private readonly IAssignmentService assign;
    private readonly IAuthorizationService access;
    private readonly AppDbContext db;

    public TicketsController(
        ITicketService ticketService,
        IAssignmentService assignmentService,
        IAuthorizationService authorizationService,
        AppDbContext db)
    {
        tickets = ticketService;
        assign = assignmentService;
        access = authorizationService;
        this.db = db;
    }

    [HttpPost]
    [ProducesResponseType(typeof(TicketDetailDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<TicketDetailDto>> Create([FromBody] CreateTicketRequest request, CancellationToken ct)
    {
        var userId = GetUserId();
        var created = await tickets.CreateTicketAsync(userId, request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<TicketSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<TicketSummaryDto>>> List([FromQuery] TicketFilterQuery query, CancellationToken ct)
    {
        var result = await tickets.GetTicketsAsync(GetUserId(), GetUserRoles(), query, ct);
        return Ok(result);
    }

    [HttpGet("duplicates")]
    [ProducesResponseType(typeof(IReadOnlyList<DuplicateTicketSuggestionDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<DuplicateTicketSuggestionDto>>> CheckDuplicates(
        [FromQuery] DuplicateCheckQuery query,
        CancellationToken ct)
    {
        var suggestions = await tickets.FindPotentialDuplicatesAsync(query, ct);
        return Ok(suggestions);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(TicketDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TicketDetailDto>> GetById(int id, CancellationToken ct)
    {
        if (!await AuthorizeTicketAccessAsync(id, ct))
        {
            return NotFound();
        }

        return Ok(await tickets.GetTicketByIdAsync(id, ct));
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(TicketDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<TicketDetailDto>> Update(int id, [FromBody] UpdateTicketRequest request, CancellationToken ct)
    {
        if (!await AuthorizeTicketAccessAsync(id, ct))
        {
            return NotFound();
        }

        return Ok(await tickets.UpdateTicketAsync(id, GetUserId(), request, ct));
    }

    [HttpPost("{id:int}/status")]
    [ProducesResponseType(typeof(TicketDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<TicketDetailDto>> ChangeStatus(int id, [FromBody] ChangeTicketStatusRequest request, CancellationToken ct)
    {
        if (!await AuthorizeTicketAccessAsync(id, ct))
        {
            return NotFound();
        }

        return Ok(await tickets.ChangeStatusAsync(id, GetUserId(), GetUserRoles(), request, ct));
    }

    [HttpPost("{id:int}/cancel")]
    [ProducesResponseType(typeof(TicketDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<TicketDetailDto>> Cancel(int id, [FromBody] CancelTicketRequest? request, CancellationToken ct)
    {
        if (!await AuthorizeTicketAccessAsync(id, ct))
        {
            return NotFound();
        }

        return Ok(await tickets.CancelTicketAsync(id, GetUserId(), GetUserRoles(), request ?? new CancelTicketRequest(null), ct));
    }

    [HttpPost("{id:int}/reopen")]
    [ProducesResponseType(typeof(TicketDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<TicketDetailDto>> Reopen(int id, [FromBody] ReopenTicketRequest? request, CancellationToken ct)
    {
        if (!await AuthorizeTicketAccessAsync(id, ct))
        {
            return NotFound();
        }

        return Ok(await tickets.ReopenTicketAsync(id, GetUserId(), GetUserRoles(), request ?? new ReopenTicketRequest(null), ct));
    }

    [HttpPost("{id:int}/assign")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.ITAdmin},{Roles.SupportManager}")]
    [ProducesResponseType(typeof(TicketDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<TicketDetailDto>> Assign(int id, [FromBody] AssignTicketRequest request, CancellationToken ct)
    {
        if (!await AuthorizeTicketAccessAsync(id, ct))
        {
            return NotFound();
        }

        await assign.AssignManuallyAsync(id, request.AgentId, GetUserId(), request.Notes, ct);
        return Ok(await tickets.GetTicketByIdAsync(id, ct));
    }

    [HttpPost("{id:int}/transfer")]
    [Authorize(Roles = Roles.SupportAgent)]
    [ProducesResponseType(typeof(TicketDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<TicketDetailDto>> Transfer(int id, [FromBody] TransferTicketRequest request, CancellationToken ct)
    {
        if (!await AuthorizeTicketAccessAsync(id, ct))
        {
            return NotFound();
        }

        await assign.TransferAsync(id, GetUserId(), request.TargetAgentId, request.Notes, ct);
        return Ok(await tickets.GetTicketByIdAsync(id, ct));
    }

    [HttpPost("{id:int}/accept")]
    [Authorize(Roles = Roles.SupportAgent)]
    [ProducesResponseType(typeof(TicketDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<TicketDetailDto>> Accept(int id, CancellationToken ct)
    {
        if (!await AuthorizeTicketAccessAsync(id, ct))
        {
            return NotFound();
        }

        await assign.AcceptAssignmentAsync(id, GetUserId(), ct);
        return Ok(await tickets.GetTicketByIdAsync(id, ct));
    }

    [HttpPost("{id:int}/reject")]
    [Authorize(Roles = Roles.SupportAgent)]
    [ProducesResponseType(typeof(TicketDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<TicketDetailDto>> Reject(int id, [FromBody] RejectAssignmentRequest? request, CancellationToken ct)
    {
        if (!await AuthorizeTicketAccessAsync(id, ct))
        {
            return NotFound();
        }

        await assign.RejectAssignmentAsync(id, GetUserId(), request?.Reason, ct);
        return Ok(await tickets.GetTicketByIdAsync(id, ct));
    }

    [HttpPost("{id:int}/link-parent")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.ITAdmin},{Roles.SupportManager}")]
    [ProducesResponseType(typeof(TicketDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<TicketDetailDto>> LinkParent(int id, [FromBody] LinkParentTicketRequest request, CancellationToken ct)
    {
        if (!await AuthorizeTicketAccessAsync(id, ct))
        {
            return NotFound();
        }

        return Ok(await tickets.LinkParentTicketAsync(id, request.ParentTicketId, GetUserId(), ct));
    }

    [HttpPost("{id:int}/comments")]
    [ProducesResponseType(typeof(TicketCommentDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<TicketCommentDto>> AddComment(int id, [FromBody] CreateCommentRequest request, CancellationToken ct)
    {
        if (!await AuthorizeTicketAccessAsync(id, ct))
        {
            return NotFound();
        }

        var comment = await tickets.AddCommentAsync(id, GetUserId(), GetUserRoles(), request, ct);
        return CreatedAtAction(nameof(GetComments), new { id }, comment);
    }

    [HttpGet("{id:int}/comments")]
    [ProducesResponseType(typeof(IReadOnlyList<TicketCommentDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TicketCommentDto>>> GetComments(int id, CancellationToken ct)
    {
        if (!await AuthorizeTicketAccessAsync(id, ct))
        {
            return NotFound();
        }

        return Ok(await tickets.GetCommentsAsync(id, GetUserRoles(), ct));
    }

    [HttpGet("{id:int}/history")]
    [ProducesResponseType(typeof(IReadOnlyList<TicketHistoryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TicketHistoryDto>>> GetHistory(int id, CancellationToken ct)
    {
        if (!await AuthorizeTicketAccessAsync(id, ct))
        {
            return NotFound();
        }

        return Ok(await tickets.GetHistoryAsync(id, ct));
    }

    [HttpPost("{id:int}/rate")]
    [ProducesResponseType(typeof(TicketRatingDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<TicketRatingDto>> Rate(int id, [FromBody] RateTicketRequest request, CancellationToken ct)
    {
        if (!await AuthorizeTicketAccessAsync(id, ct))
        {
            return NotFound();
        }

        return Ok(await tickets.RateTicketAsync(id, GetUserId(), request, ct));
    }

    private async Task<bool> AuthorizeTicketAccessAsync(int ticketId, CancellationToken ct)
    {
        Ticket? ticket = await db.Tickets.AsNoTracking().FirstOrDefaultAsync(t => t.Id == ticketId, ct);
        if (ticket is null)
        {
            return false;
        }

        var result = await access.AuthorizeAsync(User, ticket, "TicketAccess");
        return result.Succeeded;
    }

    private string GetUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    private IReadOnlyList<string> GetUserRoles() => User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();
}
