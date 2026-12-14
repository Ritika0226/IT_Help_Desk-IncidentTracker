using ITHelpDesk.Application.DTOs.Common;
using ITHelpDesk.Application.DTOs.Features;
using ITHelpDesk.Application.Interfaces;
using ITHelpDesk.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ITHelpDesk.API.Controllers;

[ApiController]
[Route("api/audit-logs")]
[Authorize(Roles = $"{Roles.SuperAdmin},{Roles.ITAdmin},{Roles.SupportManager}")]
[EnableRateLimiting("api")]
public sealed class AuditLogsController : ControllerBase
{
    private readonly IAuditLogService audit;

    public AuditLogsController(IAuditLogService auditLogService)
    {
        audit = auditLogService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<AuditLogDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<AuditLogDto>>> GetLogs([FromQuery] AuditLogFilterQuery query, CancellationToken ct)
    {
        return Ok(await audit.GetAuditLogsAsync(query, ct));
    }
}
