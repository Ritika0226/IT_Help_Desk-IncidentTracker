using System.Security.Claims;
using ITHelpDesk.Application.DTOs.Tickets;
using ITHelpDesk.Application.Interfaces;
using ITHelpDesk.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace ITHelpDesk.API.Controllers;

[ApiController]
[Route("api/tickets/{ticketId:int}/attachments")]
[Authorize]
[EnableRateLimiting("api")]
public sealed class AttachmentsController : ControllerBase
{
    private readonly IFileStorageService files;
    private readonly IAuthorizationService access;
    private readonly AppDbContext db;

    public AttachmentsController(
        IFileStorageService fileStorage,
        IAuthorizationService authorizationService,
        AppDbContext db)
    {
        files = fileStorage;
        access = authorizationService;
        this.db = db;
    }

    [HttpPost]
    [RequestSizeLimit(5_242_880)]
    [ProducesResponseType(typeof(AttachmentDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<AttachmentDto>> Upload(int ticketId, IFormFile file, CancellationToken ct)
    {
        if (!await AuthorizeTicketAccessAsync(ticketId, ct))
        {
            return NotFound();
        }

        if (file is null || file.Length == 0)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Bad Request",
                Detail = "File is required."
            });
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        await using var stream = file.OpenReadStream();
        var dto = await files.SaveAttachmentAsync(
            ticketId,
            userId,
            file.FileName,
            file.ContentType,
            stream,
            file.Length,
            ct);

        return CreatedAtAction(nameof(List), new { ticketId }, dto);
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<AttachmentDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AttachmentDto>>> List(int ticketId, CancellationToken ct)
    {
        if (!await AuthorizeTicketAccessAsync(ticketId, ct))
        {
            return NotFound();
        }

        return Ok(await files.GetAttachmentsForTicketAsync(ticketId, ct));
    }

    [HttpGet("{attachmentId:int}/download")]
    public async Task<IActionResult> Download(int ticketId, int attachmentId, CancellationToken ct)
    {
        if (!await AuthorizeTicketAccessAsync(ticketId, ct))
        {
            return NotFound();
        }

        var (content, contentType, fileName) = await files.OpenAttachmentDownloadAsync(ticketId, attachmentId, ct);
        return File(content, contentType, fileName);
    }

    private async Task<bool> AuthorizeTicketAccessAsync(int ticketId, CancellationToken ct)
    {
        var ticket = await db.Tickets.AsNoTracking().FirstOrDefaultAsync(t => t.Id == ticketId, ct);
        if (ticket is null)
        {
            return false;
        }

        var result = await access.AuthorizeAsync(User, ticket, "TicketAccess");
        return result.Succeeded;
    }
}
