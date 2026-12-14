using System.Security.Claims;
using ITHelpDesk.Application.DTOs.Features;
using ITHelpDesk.Application.Interfaces;
using ITHelpDesk.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ITHelpDesk.API.Controllers;

[ApiController]
[Authorize]
[EnableRateLimiting("api")]
public sealed class DashboardController : ControllerBase
{
    private readonly IDashboardService dashboard;

    public DashboardController(IDashboardService dashboardService)
    {
        dashboard = dashboardService;
    }

    [HttpGet("api/dashboard/employee")]
    [ProducesResponseType(typeof(EmployeeDashboardDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<EmployeeDashboardDto>> GetEmployeeStats(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        return Ok(await dashboard.GetEmployeeDashboardAsync(userId, ct));
    }

    [HttpGet("api/dashboard/agent")]
    [Authorize(Roles = $"{Roles.SupportAgent},{Roles.SupportManager},{Roles.ITAdmin},{Roles.SuperAdmin}")]
    [ProducesResponseType(typeof(AgentDashboardDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<AgentDashboardDto>> GetAgentStats(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        return Ok(await dashboard.GetAgentDashboardAsync(userId, ct));
    }

    [HttpGet("api/dashboard/admin")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.ITAdmin},{Roles.SupportManager}")]
    [ProducesResponseType(typeof(AdminDashboardDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<AdminDashboardDto>> GetAdminStats(CancellationToken ct)
    {
        return Ok(await dashboard.GetAdminDashboardAsync(ct));
    }

    [HttpGet("api/reports/export/excel")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.ITAdmin},{Roles.SupportManager}")]
    public async Task<IActionResult> ExportExcel(CancellationToken ct)
    {
        var bytes = await dashboard.ExportTicketsExcelAsync(ct);
        return File(
            bytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"tickets-report-{DateTime.UtcNow:yyyyMMdd-HHmm}.xlsx");
    }

    [HttpGet("api/reports/export/pdf")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.ITAdmin},{Roles.SupportManager}")]
    public async Task<IActionResult> ExportPdf(CancellationToken ct)
    {
        var bytes = await dashboard.ExportTicketsPdfAsync(ct);
        return File(
            bytes,
            "application/pdf",
            $"tickets-report-{DateTime.UtcNow:yyyyMMdd-HHmm}.pdf");
    }
}
