using ClosedXML.Excel;
using ITHelpDesk.Application.DTOs.Features;
using ITHelpDesk.Application.Interfaces;
using ITHelpDesk.Domain.Constants;
using ITHelpDesk.Domain.Enums;
using ITHelpDesk.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ITHelpDesk.Infrastructure.Services;

public sealed class DashboardService : IDashboardService
{
    private readonly AppDbContext db;

    public DashboardService(AppDbContext db)
    {
        this.db = db;
    }

    public async Task<EmployeeDashboardDto> GetEmployeeDashboardAsync(string userId, CancellationToken ct = default)
    {
        var counts = await db.Tickets
            .AsNoTracking()
            .Where(t => t.CreatedById == userId)
            .GroupBy(t => t.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        int CountOf(params TicketStatus[] statuses) => counts.Where(c => statuses.Contains(c.Status)).Sum(c => c.Count);

        return new EmployeeDashboardDto(
            TotalTickets: counts.Sum(c => c.Count),
            OpenTickets: CountOf(TicketStatus.Open, TicketStatus.Assigned, TicketStatus.Reopened),
            InProgressTickets: CountOf(TicketStatus.InProgress, TicketStatus.Pending),
            ResolvedTickets: CountOf(TicketStatus.Resolved),
            ClosedTickets: CountOf(TicketStatus.Closed));
    }

    public async Task<AgentDashboardDto> GetAgentDashboardAsync(string agentId, CancellationToken ct = default)
    {
        var activeStatuses = new[] { TicketStatus.Assigned, TicketStatus.InProgress, TicketStatus.Pending };

        var assignedActive = await db.Tickets
            .AsNoTracking()
            .Where(t => t.AssignedToId == agentId && activeStatuses.Contains(t.Status))
            .Select(t => new
            {
                t.Priority,
                IsBreached = t.TicketSla != null && t.TicketSla.IsBreached
            })
            .ToListAsync(ct);

        var unassignedCount = await db.Tickets
            .AsNoTracking()
            .CountAsync(t => t.AssignedToId == null && t.Status == TicketStatus.Open, ct);

        var resolvedDurations = await db.Tickets
            .AsNoTracking()
            .Where(t => t.AssignedToId == agentId && t.ResolvedAtUtc != null)
            .Select(t => new { t.CreatedAtUtc, ResolvedAtUtc = t.ResolvedAtUtc!.Value })
            .ToListAsync(ct);

        var avgHours = resolvedDurations.Count == 0
            ? 0
            : Math.Round(resolvedDurations.Average(x => (x.ResolvedAtUtc - x.CreatedAtUtc).TotalHours), 2);

        return new AgentDashboardDto(
            AssignedActiveCount: assignedActive.Count,
            OverdueCount: assignedActive.Count(x => x.IsBreached),
            CriticalAssignedCount: assignedActive.Count(x => x.Priority == TicketPriority.Critical),
            UnassignedQueueCount: unassignedCount,
            ResolvedByMeCount: resolvedDurations.Count,
            AverageResolutionHours: avgHours);
    }

    public async Task<AdminDashboardDto> GetAdminDashboardAsync(CancellationToken ct = default)
    {
        var snapshots = await db.Tickets
            .AsNoTracking()
            .Select(t => new
            {
                t.Id,
                t.Status,
                t.Priority,
                DepartmentName = t.Department != null ? t.Department.Name : "Unassigned",
                CategoryName = t.Category.Name,
                t.CreatedAtUtc,
                t.ResolvedAtUtc,
                HasSla = t.TicketSla != null,
                IsBreached = t.TicketSla != null && t.TicketSla.IsBreached,
                FirstResponseAtUtc = t.TicketSla != null ? t.TicketSla.FirstResponseAtUtc : null
            })
            .ToListAsync(ct);

        var total = snapshots.Count;
        var openCount = snapshots.Count(s => s.Status is TicketStatus.Open or TicketStatus.Assigned or TicketStatus.InProgress or TicketStatus.Pending or TicketStatus.Reopened);
        var resolvedCount = snapshots.Count(s => s.Status is TicketStatus.Resolved or TicketStatus.Closed);
        var breachedCount = snapshots.Count(s => s.IsBreached);
        var slaTracked = snapshots.Count(s => s.HasSla);
        var compliance = slaTracked == 0 ? 100.0 : Math.Round(((slaTracked - breachedCount) / (double)slaTracked) * 100.0, 2);

        var responseTimes = snapshots
            .Where(s => s.FirstResponseAtUtc.HasValue)
            .Select(s => (s.FirstResponseAtUtc!.Value - s.CreatedAtUtc).TotalMinutes)
            .ToList();

        var resolutionTimes = snapshots
            .Where(s => s.ResolvedAtUtc.HasValue)
            .Select(s => (s.ResolvedAtUtc!.Value - s.CreatedAtUtc).TotalHours)
            .ToList();

        var reopenedTicketIds = await db.TicketHistories
            .AsNoTracking()
            .Where(h => h.Action == "StatusChanged" && h.NewValue != null && h.NewValue.StartsWith("Reopened"))
            .Select(h => h.TicketId)
            .Distinct()
            .CountAsync(ct);

        var reopenedPercent = total == 0 ? 0 : Math.Round((reopenedTicketIds / (double)total) * 100.0, 2);

        var byStatus = snapshots.GroupBy(s => s.Status.ToString())
            .Select(g => new LabelCountDto(g.Key, g.Count())).ToList();
        var byPriority = snapshots.GroupBy(s => s.Priority.ToString())
            .Select(g => new LabelCountDto(g.Key, g.Count())).ToList();
        var byDepartment = snapshots.GroupBy(s => s.DepartmentName)
            .Select(g => new LabelCountDto(g.Key, g.Count())).ToList();
        var byCategory = snapshots.GroupBy(s => s.CategoryName)
            .Select(g => new LabelCountDto(g.Key, g.Count())).ToList();

        var agentWorkload = await GetAgentWorkloadAsync(ct);

        var sixMonthsAgo = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(-5);
        var monthlyTrend = Enumerable.Range(0, 6)
            .Select(offset =>
            {
                var monthStart = sixMonthsAgo.AddMonths(offset);
                var monthEnd = monthStart.AddMonths(1);
                var created = snapshots.Count(s => s.CreatedAtUtc >= monthStart && s.CreatedAtUtc < monthEnd);
                var resolved = snapshots.Count(s => s.ResolvedAtUtc.HasValue && s.ResolvedAtUtc.Value >= monthStart && s.ResolvedAtUtc.Value < monthEnd);
                return new MonthlyTrendDto(monthStart.ToString("yyyy-MM"), created, resolved);
            })
            .ToList();

        return new AdminDashboardDto(
            TotalTickets: total,
            OpenTickets: openCount,
            ResolvedTickets: resolvedCount,
            BreachedTickets: breachedCount,
            SlaCompliancePercent: compliance,
            AverageFirstResponseMinutes: responseTimes.Count == 0 ? 0 : Math.Round(responseTimes.Average(), 2),
            AverageResolutionHours: resolutionTimes.Count == 0 ? 0 : Math.Round(resolutionTimes.Average(), 2),
            ReopenedPercent: reopenedPercent,
            ByStatus: byStatus,
            ByPriority: byPriority,
            ByDepartment: byDepartment,
            ByCategory: byCategory,
            AgentWorkload: agentWorkload,
            MonthlyTrend: monthlyTrend);
    }

    public async Task<byte[]> ExportTicketsExcelAsync(CancellationToken ct = default)
    {
        var rows = await LoadReportRowsAsync(ct);

        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Tickets Report");

        string[] headers =
        [
            "Ticket #", "Title", "Priority", "Status", "Category", "Department",
            "Created By", "Assigned To", "Escalation", "SLA Breached", "Created (UTC)", "Resolved (UTC)"
        ];

        for (var c = 0; c < headers.Length; c++)
        {
            var cell = sheet.Cell(1, c + 1);
            cell.Value = headers[c];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.LightGray;
        }

        for (var i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            var rowNum = i + 2;
            sheet.Cell(rowNum, 1).Value = r.TicketNumber;
            sheet.Cell(rowNum, 2).Value = r.Title;
            sheet.Cell(rowNum, 3).Value = r.Priority;
            sheet.Cell(rowNum, 4).Value = r.Status;
            sheet.Cell(rowNum, 5).Value = r.Category;
            sheet.Cell(rowNum, 6).Value = r.Department;
            sheet.Cell(rowNum, 7).Value = r.CreatedBy;
            sheet.Cell(rowNum, 8).Value = r.AssignedTo;
            sheet.Cell(rowNum, 9).Value = r.EscalationLevel;
            sheet.Cell(rowNum, 10).Value = r.IsBreached ? "Yes" : "No";
            sheet.Cell(rowNum, 11).Value = r.CreatedAtUtc.ToString("yyyy-MM-dd HH:mm");
            sheet.Cell(rowNum, 12).Value = r.ResolvedAtUtc?.ToString("yyyy-MM-dd HH:mm") ?? "-";
        }

        sheet.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public async Task<byte[]> ExportTicketsPdfAsync(CancellationToken ct = default)
    {
        var summary = await GetAdminDashboardAsync(ct);
        var rows = await LoadReportRowsAsync(ct);

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(24);
                page.DefaultTextStyle(x => x.FontSize(9));

                page.Header().Column(col =>
                {
                    col.Item().Text("ResolveX - Incident Summary Report").FontSize(16).SemiBold();
                    col.Item().Text($"Generated UTC: {DateTime.UtcNow:yyyy-MM-dd HH:mm}").FontSize(8).FontColor(Colors.Grey.Darken1);
                    col.Item().PaddingTop(6).Text(
                        $"Total: {summary.TotalTickets} | Open: {summary.OpenTickets} | Resolved: {summary.ResolvedTickets} | " +
                        $"SLA Breached: {summary.BreachedTickets} | SLA Compliance: {summary.SlaCompliancePercent}%");
                });

                page.Content().PaddingTop(10).Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(1.4f);
                        columns.RelativeColumn(2.6f);
                        columns.RelativeColumn(1.0f);
                        columns.RelativeColumn(1.1f);
                        columns.RelativeColumn(1.2f);
                        columns.RelativeColumn(1.5f);
                        columns.RelativeColumn(1.0f);
                        columns.RelativeColumn(1.4f);
                    });

                    table.Header(header =>
                    {
                        foreach (var title in new[] { "Ticket #", "Title", "Priority", "Status", "Category", "Assigned To", "SLA", "Created UTC" })
                        {
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(4).Text(title).SemiBold();
                        }
                    });

                    foreach (var r in rows.Take(150))
                    {
                        table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(r.TicketNumber);
                        table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(r.Title);
                        table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(r.Priority);
                        table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(r.Status);
                        table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(r.Category);
                        table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(r.AssignedTo);
                        table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(r.IsBreached ? "Breached" : "OK");
                        table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(r.CreatedAtUtc.ToString("yyyy-MM-dd HH:mm"));
                    }
                });

                page.Footer().AlignRight().Text(x =>
                {
                    x.Span("Page ");
                    x.CurrentPageNumber();
                    x.Span(" of ");
                    x.TotalPages();
                });
            });
        });

        return document.GeneratePdf();
    }

    private async Task<List<AgentPerformanceDto>> GetAgentWorkloadAsync(CancellationToken ct)
    {
        var agentRoleId = await db.Roles
            .Where(r => r.Name == Roles.SupportAgent)
            .Select(r => r.Id)
            .FirstOrDefaultAsync(ct);

        if (agentRoleId is null)
        {
            return [];
        }

        var agents = await (
            from u in db.Users.AsNoTracking()
            join ur in db.UserRoles on u.Id equals ur.UserId
            where ur.RoleId == agentRoleId
            select new { u.Id, u.FullName }
        ).ToListAsync(ct);

        var ticketStats = await db.Tickets
            .AsNoTracking()
            .Where(t => t.AssignedToId != null)
            .Select(t => new
            {
                AgentId = t.AssignedToId!,
                IsActive = t.Status == TicketStatus.Assigned || t.Status == TicketStatus.InProgress || t.Status == TicketStatus.Pending,
                IsResolved = t.Status == TicketStatus.Resolved || t.Status == TicketStatus.Closed,
                IsBreached = t.TicketSla != null && t.TicketSla.IsBreached
            })
            .ToListAsync(ct);

        return agents.Select(a =>
        {
            var mine = ticketStats.Where(t => t.AgentId == a.Id).ToList();
            return new AgentPerformanceDto(
                a.Id,
                a.FullName,
                mine.Count(x => x.IsActive),
                mine.Count(x => x.IsResolved),
                mine.Count(x => x.IsBreached));
        }).ToList();
    }

    private async Task<List<TicketReportRow>> LoadReportRowsAsync(CancellationToken ct)
    {
        return await db.Tickets
            .AsNoTracking()
            .OrderByDescending(t => t.CreatedAtUtc)
            .Select(t => new TicketReportRow(
                t.TicketNumber,
                t.Title,
                t.Priority.ToString(),
                t.Status.ToString(),
                t.Category.Name,
                t.Department != null ? t.Department.Name : "-",
                t.CreatedBy.FullName,
                t.AssignedTo != null ? t.AssignedTo.FullName : "Unassigned",
                t.EscalationLevel,
                t.TicketSla != null && t.TicketSla.IsBreached,
                t.CreatedAtUtc,
                t.ResolvedAtUtc))
            .ToListAsync(ct);
    }

    private sealed record TicketReportRow(
        string TicketNumber,
        string Title,
        string Priority,
        string Status,
        string Category,
        string Department,
        string CreatedBy,
        string AssignedTo,
        int EscalationLevel,
        bool IsBreached,
        DateTime CreatedAtUtc,
        DateTime? ResolvedAtUtc);
}
