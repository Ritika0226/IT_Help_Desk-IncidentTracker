using System.Data;
using ITHelpDesk.Application.DTOs.Common;
using ITHelpDesk.Application.DTOs.Tickets;
using ITHelpDesk.Application.Exceptions;
using ITHelpDesk.Application.Interfaces;
using ITHelpDesk.Domain.Constants;
using ITHelpDesk.Domain.Entities;
using ITHelpDesk.Domain.Enums;
using ITHelpDesk.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace ITHelpDesk.Infrastructure.Services;

public sealed class TicketService : ITicketService
{
    private static readonly SemaphoreSlim SequenceLock = new(1, 1);

    private static readonly HashSet<string> StopWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "the", "and", "for", "with", "that", "this", "from", "have", "not", "are", "was", "were",
        "unable", "cannot", "issue", "problem", "help", "please", "need", "error"
    };

    private readonly AppDbContext db;
    private readonly ITicketWorkflowService workflow;
    private readonly IAssignmentService assign;
    private readonly ISlaCalculator sla;
    private readonly INotificationService notify;
    private readonly IConfiguration config;

    public TicketService(
        AppDbContext db,
        ITicketWorkflowService workflowService,
        IAssignmentService assignmentService,
        ISlaCalculator slaCalculator,
        INotificationService notificationService,
        IConfiguration configuration)
    {
        this.db = db;
        workflow = workflowService;
        assign = assignmentService;
        sla = slaCalculator;
        notify = notificationService;
        config = configuration;
    }

    public async Task<TicketDetailDto> CreateTicketAsync(string userId, CreateTicketRequest request, CancellationToken ct = default)
    {
        var categoryExists = await db.Categories.AnyAsync(c => c.Id == request.CategoryId && c.IsActive, ct);
        if (!categoryExists)
        {
            throw new BadRequestException("Selected category does not exist or is inactive.");
        }

        if (request.SubCategoryId.HasValue)
        {
            var subValid = await db.SubCategories.AnyAsync(
                s => s.Id == request.SubCategoryId.Value && s.CategoryId == request.CategoryId && s.IsActive,
                ct);
            if (!subValid)
            {
                throw new BadRequestException("Selected sub-category is invalid for the chosen category.");
            }
        }

        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new NotFoundException("Creator user not found.");

        var departmentId = request.DepartmentId ?? user.DepartmentId;
        if (departmentId.HasValue)
        {
            var deptValid = await db.Departments.AnyAsync(d => d.Id == departmentId.Value && d.IsActive, ct);
            if (!deptValid)
            {
                throw new BadRequestException("Selected department does not exist or is inactive.");
            }
        }

        var now = DateTime.UtcNow;
        var ticketNumber = await GenerateTicketNumberAsync(now.Year, ct);

        var ticket = new Ticket
        {
            TicketNumber = ticketNumber,
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            Priority = request.Priority,
            Status = TicketStatus.Open,
            CategoryId = request.CategoryId,
            SubCategoryId = request.SubCategoryId,
            DepartmentId = departmentId,
            CreatedById = userId,
            EscalationLevel = 0,
            CreatedAtUtc = now
        };

        db.Tickets.Add(ticket);
        await db.SaveChangesAsync(ct);

        db.TicketHistories.Add(new TicketHistory
        {
            TicketId = ticket.Id,
            ChangedById = userId,
            Action = "Created",
            OldValue = null,
            NewValue = $"Status=Open, Priority={ticket.Priority}",
            TimestampUtc = now
        });

        await CreateTicketSlaAsync(ticket, ct);
        await db.SaveChangesAsync(ct);

        await assign.AutoAssignAsync(ticket, excludedAgentId: null, ct);

        if (ticket.Priority == TicketPriority.Critical)
        {
            await notify.NotifyRoleAsync(
                Roles.SupportManager,
                "Critical Incident Created",
                $"Critical ticket {ticket.TicketNumber}: {ticket.Title} requires immediate attention.",
                ticket.Id,
                ct);
        }

        return await GetTicketByIdAsync(ticket.Id, ct);
    }

    public async Task<PagedResult<TicketSummaryDto>> GetTicketsAsync(
        string userId,
        IReadOnlyList<string> roles,
        TicketFilterQuery query,
        CancellationToken ct = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var tickets = db.Tickets
            .AsNoTracking()
            .Include(t => t.Category)
            .Include(t => t.SubCategory)
            .Include(t => t.Department)
            .Include(t => t.CreatedBy)
            .Include(t => t.AssignedTo)
            .Include(t => t.TicketSla)
            .AsQueryable();

        // Scope query strictly by role
        var isManagerOrAdmin = roles.Any(r => r is Roles.SuperAdmin or Roles.ITAdmin or Roles.SupportManager);
        if (!isManagerOrAdmin)
        {
            if (roles.Contains(Roles.SupportAgent))
            {
                var agentSkillCategoryIds = await db.AgentSkills
                    .Where(s => s.AgentId == userId)
                    .Select(s => s.CategoryId)
                    .ToListAsync(ct);

                var agentDeptId = await db.Users
                    .Where(u => u.Id == userId)
                    .Select(u => u.DepartmentId)
                    .FirstOrDefaultAsync(ct);

                tickets = tickets.Where(t =>
                    t.AssignedToId == userId ||
                    t.CreatedById == userId ||
                    agentSkillCategoryIds.Contains(t.CategoryId) ||
                    (agentDeptId.HasValue && t.DepartmentId == agentDeptId.Value));
            }
            else
            {
                tickets = tickets.Where(t => t.CreatedById == userId);
            }
        }

        if (query.Status.HasValue)
            tickets = tickets.Where(t => t.Status == query.Status.Value);

        if (query.Priority.HasValue)
            tickets = tickets.Where(t => t.Priority == query.Priority.Value);

        if (query.CategoryId.HasValue)
            tickets = tickets.Where(t => t.CategoryId == query.CategoryId.Value);

        if (!string.IsNullOrWhiteSpace(query.AssignedToId))
            tickets = tickets.Where(t => t.AssignedToId == query.AssignedToId);

        if (query.UnassignedOnly == true)
            tickets = tickets.Where(t => t.AssignedToId == null);

        if (query.ActiveOnly)
        {
            tickets = tickets.Where(t =>
                t.Status == TicketStatus.Assigned ||
                t.Status == TicketStatus.InProgress ||
                t.Status == TicketStatus.Pending);
        }

        if (query.FromUtc.HasValue)
            tickets = tickets.Where(t => t.CreatedAtUtc >= query.FromUtc.Value);

        if (query.ToUtc.HasValue)
            tickets = tickets.Where(t => t.CreatedAtUtc <= query.ToUtc.Value);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            tickets = tickets.Where(t =>
                t.TicketNumber.ToLower().Contains(term) ||
                t.Title.ToLower().Contains(term) ||
                t.Description.ToLower().Contains(term));
        }

        var isAsc = string.Equals(query.SortDir, "asc", StringComparison.OrdinalIgnoreCase);
        tickets = query.SortBy.ToLowerInvariant() switch
        {
            "priority" => isAsc ? tickets.OrderBy(t => t.Priority) : tickets.OrderByDescending(t => t.Priority),
            "status" => isAsc ? tickets.OrderBy(t => t.Status) : tickets.OrderByDescending(t => t.Status),
            "ticketnumber" => isAsc ? tickets.OrderBy(t => t.TicketNumber) : tickets.OrderByDescending(t => t.TicketNumber),
            _ => isAsc ? tickets.OrderBy(t => t.CreatedAtUtc) : tickets.OrderByDescending(t => t.CreatedAtUtc)
        };

        var totalCount = await tickets.CountAsync(ct);

        var items = await tickets
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(t => new TicketSummaryDto(
                t.Id,
                t.TicketNumber,
                t.Title,
                t.Priority,
                t.Status,
                t.CategoryId,
                t.Category.Name,
                t.SubCategory != null ? t.SubCategory.Name : null,
                t.DepartmentId,
                t.Department != null ? t.Department.Name : null,
                t.CreatedById,
                t.CreatedBy.FullName,
                t.AssignedToId,
                t.AssignedTo != null ? t.AssignedTo.FullName : null,
                t.EscalationLevel,
                t.TicketSla != null && t.TicketSla.IsBreached,
                t.TicketSla != null ? t.TicketSla.ResolutionDeadlineUtc : null,
                t.CreatedAtUtc,
                t.ResolvedAtUtc,
                t.RowVersion))
            .ToListAsync(ct);

        return new PagedResult<TicketSummaryDto>(items, totalCount, page, pageSize);
    }

    public async Task<TicketDetailDto> GetTicketByIdAsync(int ticketId, CancellationToken ct = default)
    {
        var ticket = await db.Tickets
            .AsNoTracking()
            .Include(t => t.Category)
            .Include(t => t.SubCategory)
            .Include(t => t.Department)
            .Include(t => t.CreatedBy)
            .Include(t => t.AssignedTo)
            .Include(t => t.ParentTicket)
            .Include(t => t.TicketSla)
            .Include(t => t.Rating)
            .FirstOrDefaultAsync(t => t.Id == ticketId, ct)
            ?? throw new NotFoundException("Ticket not found.");

        return MapToDetailDto(ticket);
    }

    public async Task<TicketDetailDto> UpdateTicketAsync(int ticketId, string userId, UpdateTicketRequest request, CancellationToken ct = default)
    {
        var ticket = await db.Tickets.FirstOrDefaultAsync(t => t.Id == ticketId, ct)
            ?? throw new NotFoundException("Ticket not found.");

        if (ticket.Status is TicketStatus.Closed or TicketStatus.Cancelled)
        {
            throw new BadRequestException("Closed or cancelled tickets cannot be edited without reopening.");
        }

        var categoryExists = await db.Categories.AnyAsync(c => c.Id == request.CategoryId && c.IsActive, ct);
        if (!categoryExists)
        {
            throw new BadRequestException("Selected category does not exist or is inactive.");
        }

        if (request.SubCategoryId.HasValue)
        {
            var subValid = await db.SubCategories.AnyAsync(
                s => s.Id == request.SubCategoryId.Value && s.CategoryId == request.CategoryId && s.IsActive,
                ct);
            if (!subValid)
            {
                throw new BadRequestException("Selected sub-category is invalid for the chosen category.");
            }
        }

        // Apply optimistic concurrency check via original RowVersion
        db.Entry(ticket).Property(t => t.RowVersion).OriginalValue = request.RowVersion;

        var now = DateTime.UtcNow;
        if (ticket.Priority != request.Priority)
        {
            db.TicketHistories.Add(new TicketHistory
            {
                TicketId = ticket.Id,
                ChangedById = userId,
                Action = "PriorityChanged",
                OldValue = ticket.Priority.ToString(),
                NewValue = request.Priority.ToString(),
                TimestampUtc = now
            });
            ticket.Priority = request.Priority;
        }

        ticket.Title = request.Title.Trim();
        ticket.Description = request.Description.Trim();
        ticket.CategoryId = request.CategoryId;
        ticket.SubCategoryId = request.SubCategoryId;
        ticket.UpdatedAtUtc = now;

        await db.SaveChangesAsync(ct);
        return await GetTicketByIdAsync(ticket.Id, ct);
    }

    public async Task<TicketDetailDto> ChangeStatusAsync(
        int ticketId,
        string userId,
        IReadOnlyList<string> roles,
        ChangeTicketStatusRequest request,
        CancellationToken ct = default)
    {
        var ticket = await db.Tickets
            .Include(t => t.TicketSla)
            .FirstOrDefaultAsync(t => t.Id == ticketId, ct)
            ?? throw new NotFoundException("Ticket not found.");

        workflow.EnsureValidTransition(ticket.Status, request.NewStatus, roles, ticket, userId);

        db.Entry(ticket).Property(t => t.RowVersion).OriginalValue = request.RowVersion;

        var now = DateTime.UtcNow;
        var oldStatus = ticket.Status;
        ticket.Status = request.NewStatus;
        ticket.UpdatedAtUtc = now;

        HandleSlaPauseAndCompletion(ticket, oldStatus, request.NewStatus, now);

        db.TicketHistories.Add(new TicketHistory
        {
            TicketId = ticket.Id,
            ChangedById = userId,
            Action = "StatusChanged",
            OldValue = oldStatus.ToString(),
            NewValue = string.IsNullOrWhiteSpace(request.Reason)
                ? request.NewStatus.ToString()
                : $"{request.NewStatus} ({request.Reason.Trim()})",
            TimestampUtc = now
        });

        await db.SaveChangesAsync(ct);

        var isResolved = request.NewStatus == TicketStatus.Resolved;
        await notify.NotifyAsync(
            ticket.CreatedById,
            isResolved ? "Your ticket has been resolved" : "Ticket Status Updated",
            isResolved
                ? $"Ticket {ticket.TicketNumber} was resolved by support.{(string.IsNullOrWhiteSpace(request.Reason) ? string.Empty : $" Resolution: {request.Reason.Trim()}")}"
                : $"Ticket {ticket.TicketNumber} changed status from {oldStatus} to {request.NewStatus}.",
            ticket.Id,
            ct);

        return await GetTicketByIdAsync(ticket.Id, ct);
    }

    public async Task<TicketDetailDto> CancelTicketAsync(
        int ticketId,
        string userId,
        IReadOnlyList<string> roles,
        CancelTicketRequest request,
        CancellationToken ct = default)
    {
        var ticket = await db.Tickets.FirstOrDefaultAsync(t => t.Id == ticketId, ct)
            ?? throw new NotFoundException("Ticket not found.");

        return await ChangeStatusAsync(
            ticketId,
            userId,
            roles,
            new ChangeTicketStatusRequest(TicketStatus.Cancelled, request.Reason, ticket.RowVersion),
            ct);
    }

    public async Task<TicketDetailDto> ReopenTicketAsync(
        int ticketId,
        string userId,
        IReadOnlyList<string> roles,
        ReopenTicketRequest request,
        CancellationToken ct = default)
    {
        var ticket = await db.Tickets.FirstOrDefaultAsync(t => t.Id == ticketId, ct)
            ?? throw new NotFoundException("Ticket not found.");

        return await ChangeStatusAsync(
            ticketId,
            userId,
            roles,
            new ChangeTicketStatusRequest(TicketStatus.Reopened, request.Reason, ticket.RowVersion),
            ct);
    }

    public async Task<TicketCommentDto> AddCommentAsync(
        int ticketId,
        string userId,
        IReadOnlyList<string> roles,
        CreateCommentRequest request,
        CancellationToken ct = default)
    {
        var ticket = await db.Tickets
            .Include(t => t.TicketSla)
            .FirstOrDefaultAsync(t => t.Id == ticketId, ct)
            ?? throw new NotFoundException("Ticket not found.");

        var isStaff = roles.Any(r => r is Roles.SupportAgent or Roles.SupportManager or Roles.ITAdmin or Roles.SuperAdmin);
        if (request.IsInternal && !isStaff)
        {
            throw new ForbiddenException("Only support agents, managers, or admins can post internal notes.");
        }

        var now = DateTime.UtcNow;
        var comment = new TicketComment
        {
            TicketId = ticket.Id,
            AuthorId = userId,
            Content = request.Content.Trim(),
            IsInternal = request.IsInternal,
            CreatedAtUtc = now
        };

        db.TicketComments.Add(comment);

        // Record first public response from support staff for Response SLA tracking
        if (isStaff && !request.IsInternal && ticket.TicketSla is not null && ticket.TicketSla.FirstResponseAtUtc is null)
        {
            ticket.TicketSla.FirstResponseAtUtc = now;
        }

        await db.SaveChangesAsync(ct);

        if (!request.IsInternal)
        {
            var notifyUserId = userId == ticket.CreatedById ? ticket.AssignedToId : ticket.CreatedById;
            if (!string.IsNullOrEmpty(notifyUserId))
            {
                await notify.NotifyAsync(
                    notifyUserId,
                    "New Ticket Comment",
                    $"New comment added on ticket {ticket.TicketNumber}.",
                    ticket.Id,
                    ct);
            }
        }

        var authorName = await db.Users
            .Where(u => u.Id == userId)
            .Select(u => u.FullName)
            .FirstOrDefaultAsync(ct) ?? string.Empty;

        return new TicketCommentDto(comment.Id, comment.AuthorId, authorName, comment.Content, comment.IsInternal, comment.CreatedAtUtc);
    }

    public async Task<IReadOnlyList<TicketCommentDto>> GetCommentsAsync(
        int ticketId,
        IReadOnlyList<string> roles,
        CancellationToken ct = default)
    {
        var isStaff = roles.Any(r => r is Roles.SupportAgent or Roles.SupportManager or Roles.ITAdmin or Roles.SuperAdmin);

        var query = db.TicketComments
            .AsNoTracking()
            .Where(c => c.TicketId == ticketId);

        if (!isStaff)
        {
            query = query.Where(c => !c.IsInternal);
        }

        return await query
            .OrderBy(c => c.CreatedAtUtc)
            .Select(c => new TicketCommentDto(
                c.Id,
                c.AuthorId,
                c.Author.FullName,
                c.Content,
                c.IsInternal,
                c.CreatedAtUtc))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<TicketHistoryDto>> GetHistoryAsync(int ticketId, CancellationToken ct = default)
    {
        return await db.TicketHistories
            .AsNoTracking()
            .Where(h => h.TicketId == ticketId)
            .OrderByDescending(h => h.TimestampUtc)
            .Select(h => new TicketHistoryDto(
                h.Id,
                h.ChangedById,
                h.ChangedBy.FullName,
                h.Action,
                h.OldValue,
                h.NewValue,
                h.TimestampUtc))
            .ToListAsync(ct);
    }

    public async Task<TicketRatingDto> RateTicketAsync(int ticketId, string userId, RateTicketRequest request, CancellationToken ct = default)
    {
        var ticket = await db.Tickets
            .Include(t => t.Rating)
            .FirstOrDefaultAsync(t => t.Id == ticketId, ct)
            ?? throw new NotFoundException("Ticket not found.");

        if (ticket.CreatedById != userId)
        {
            throw new ForbiddenException("Only the ticket creator can submit a rating.");
        }

        if (ticket.Status is not (TicketStatus.Resolved or TicketStatus.Closed))
        {
            throw new BadRequestException("Only resolved or closed tickets can be rated.");
        }

        if (ticket.Rating is not null)
        {
            throw new ConflictException("This ticket has already been rated.");
        }

        var rating = new TicketRating
        {
            TicketId = ticket.Id,
            RatedById = userId,
            Score = request.Score,
            Feedback = request.Feedback?.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        };

        db.TicketRatings.Add(rating);
        await db.SaveChangesAsync(ct);

        return new TicketRatingDto(rating.Score, rating.Feedback, rating.CreatedAtUtc);
    }

    public async Task<IReadOnlyList<DuplicateTicketSuggestionDto>> FindPotentialDuplicatesAsync(
        DuplicateCheckQuery query,
        CancellationToken ct = default)
    {
        var cutoff = DateTime.UtcNow.AddHours(-2);
        var candidates = await db.Tickets
            .AsNoTracking()
            .Where(t => t.CategoryId == query.CategoryId
                        && (query.DepartmentId == null || t.DepartmentId == query.DepartmentId)
                        && t.CreatedAtUtc >= cutoff
                        && t.Status != TicketStatus.Cancelled)
            .Select(t => new { t.Id, t.TicketNumber, t.Title, t.Description, t.Status, t.CreatedAtUtc })
            .ToListAsync(ct);

        var sourceTokens = Tokenize($"{query.Title} {query.Description}");
        if (sourceTokens.Count == 0)
        {
            return [];
        }

        var results = new List<DuplicateTicketSuggestionDto>();
        foreach (var c in candidates)
        {
            var candidateTokens = Tokenize($"{c.Title} {c.Description}");
            if (candidateTokens.Count == 0)
            {
                continue;
            }

            var intersection = sourceTokens.Intersect(candidateTokens).Count();
            var union = sourceTokens.Union(candidateTokens).Count();
            var similarity = union == 0 ? 0 : Math.Round((double)intersection / union, 2);

            if (similarity >= 0.2)
            {
                results.Add(new DuplicateTicketSuggestionDto(
                    c.Id,
                    c.TicketNumber,
                    c.Title,
                    c.Status,
                    similarity,
                    c.CreatedAtUtc));
            }
        }

        return results
            .OrderByDescending(r => r.SimilarityScore)
            .ThenByDescending(r => r.CreatedAtUtc)
            .Take(5)
            .ToList();
    }

    public async Task<TicketDetailDto> LinkParentTicketAsync(int ticketId, int parentTicketId, string actorUserId, CancellationToken ct = default)
    {
        if (ticketId == parentTicketId)
        {
            throw new BadRequestException("A ticket cannot be linked to itself as a parent.");
        }

        var ticket = await db.Tickets.FirstOrDefaultAsync(t => t.Id == ticketId, ct)
            ?? throw new NotFoundException("Ticket not found.");

        var parent = await db.Tickets.FirstOrDefaultAsync(t => t.Id == parentTicketId, ct)
            ?? throw new NotFoundException("Parent ticket not found.");

        if (parent.ParentTicketId == ticketId)
        {
            throw new BadRequestException("Circular parent-child ticket linking is not allowed.");
        }

        var oldParent = ticket.ParentTicketId?.ToString();
        ticket.ParentTicketId = parent.Id;
        ticket.UpdatedAtUtc = DateTime.UtcNow;

        db.TicketHistories.Add(new TicketHistory
        {
            TicketId = ticket.Id,
            ChangedById = actorUserId,
            Action = "ParentLinked",
            OldValue = oldParent,
            NewValue = parent.TicketNumber,
            TimestampUtc = DateTime.UtcNow
        });

        await db.SaveChangesAsync(ct);
        return await GetTicketByIdAsync(ticket.Id, ct);
    }

    private async Task<string> GenerateTicketNumberAsync(int year, CancellationToken ct)
    {
        await SequenceLock.WaitAsync(ct);
        try
        {
            await using var tx = db.Database.IsRelational()
                ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct)
                : null;

            var sequence = await db.TicketSequences.FirstOrDefaultAsync(s => s.Year == year, ct);
            if (sequence is null)
            {
                sequence = new TicketSequence { Year = year, LastNumber = 1 };
                db.TicketSequences.Add(sequence);
            }
            else
            {
                sequence.LastNumber++;
            }

            await db.SaveChangesAsync(ct);
            if (tx is not null)
            {
                await tx.CommitAsync(ct);
            }

            return $"INC-{year}-{sequence.LastNumber:D4}";
        }
        finally
        {
            SequenceLock.Release();
        }
    }

    private async Task CreateTicketSlaAsync(Ticket ticket, CancellationToken ct)
    {
        var policy = await db.SlaPolicies
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Priority == ticket.Priority && p.IsActive, ct);

        if (policy is null)
        {
            return;
        }

        var holidays = await db.Holidays
            .AsNoTracking()
            .Select(h => h.Date)
            .ToListAsync(ct);

        var (workStart, workEnd, tzId) = ReadBusinessHoursConfig();

        var responseDeadline = sla.AddBusinessMinutes(
            ticket.CreatedAtUtc,
            policy.ResponseTimeMinutes,
            holidays,
            workStart,
            workEnd,
            tzId);

        var resolutionDeadline = sla.AddBusinessMinutes(
            ticket.CreatedAtUtc,
            policy.ResolutionTimeMinutes,
            holidays,
            workStart,
            workEnd,
            tzId);

        db.TicketSlas.Add(new TicketSla
        {
            TicketId = ticket.Id,
            SlaPolicyId = policy.Id,
            ResponseDeadlineUtc = responseDeadline,
            ResolutionDeadlineUtc = resolutionDeadline
        });
    }

    private void HandleSlaPauseAndCompletion(Ticket ticket, TicketStatus oldStatus, TicketStatus newStatus, DateTime now)
    {
        if (newStatus == TicketStatus.Resolved)
        {
            ticket.ResolvedAtUtc = now;
        }
        else if (newStatus == TicketStatus.Closed)
        {
            ticket.ClosedAtUtc = now;
        }
        else if (newStatus == TicketStatus.Reopened)
        {
            ticket.ResolvedAtUtc = null;
            ticket.ClosedAtUtc = null;
        }

        if (ticket.TicketSla is null)
        {
            return;
        }

        if (newStatus == TicketStatus.Pending && ticket.TicketSla.PausedAtUtc is null)
        {
            ticket.TicketSla.PausedAtUtc = now;
        }
        else if (oldStatus == TicketStatus.Pending && newStatus == TicketStatus.InProgress && ticket.TicketSla.PausedAtUtc.HasValue)
        {
            var pausedSpan = now - ticket.TicketSla.PausedAtUtc.Value;
            var pausedMinutes = Math.Max(0, (int)Math.Round(pausedSpan.TotalMinutes));
            ticket.TicketSla.TotalPausedMinutes += pausedMinutes;
            ticket.TicketSla.ResponseDeadlineUtc = ticket.TicketSla.ResponseDeadlineUtc.Add(pausedSpan);
            ticket.TicketSla.ResolutionDeadlineUtc = ticket.TicketSla.ResolutionDeadlineUtc.Add(pausedSpan);
            ticket.TicketSla.PausedAtUtc = null;
        }
    }

    private (TimeSpan WorkStart, TimeSpan WorkEnd, string TimeZoneId) ReadBusinessHoursConfig()
    {
        var startStr = config["Sla:WorkStart"] ?? "09:00:00";
        var endStr = config["Sla:WorkEnd"] ?? "18:00:00";
        var tzId = config["Sla:TimeZoneId"] ?? "UTC";

        _ = TimeSpan.TryParse(startStr, out var workStart);
        _ = TimeSpan.TryParse(endStr, out var workEnd);

        return (
            workStart == default ? TimeSpan.FromHours(9) : workStart,
            workEnd == default ? TimeSpan.FromHours(18) : workEnd,
            tzId);
    }

    private static HashSet<string> Tokenize(string text)
    {
        var tokens = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var current = new List<char>();

        foreach (var ch in text)
        {
            if (char.IsLetterOrDigit(ch))
            {
                current.Add(char.ToLowerInvariant(ch));
            }
            else if (current.Count > 0)
            {
                var word = new string(current.ToArray());
                current.Clear();
                if (word.Length >= 3 && !StopWords.Contains(word))
                {
                    tokens.Add(word);
                }
            }
        }

        if (current.Count > 0)
        {
            var word = new string(current.ToArray());
            if (word.Length >= 3 && !StopWords.Contains(word))
            {
                tokens.Add(word);
            }
        }

        return tokens;
    }

    private static TicketDetailDto MapToDetailDto(Ticket t)
    {
        return new TicketDetailDto(
            t.Id,
            t.TicketNumber,
            t.Title,
            t.Description,
            t.Priority,
            t.Status,
            t.CategoryId,
            t.Category.Name,
            t.SubCategoryId,
            t.SubCategory?.Name,
            t.DepartmentId,
            t.Department?.Name,
            t.CreatedById,
            t.CreatedBy.FullName,
            t.AssignedToId,
            t.AssignedTo?.FullName,
            t.ParentTicketId,
            t.ParentTicket?.TicketNumber,
            t.EscalationLevel,
            t.CreatedAtUtc,
            t.UpdatedAtUtc,
            t.ResolvedAtUtc,
            t.ClosedAtUtc,
            t.RowVersion,
            t.TicketSla is null
                ? null
                : new TicketSlaDto(
                    t.TicketSla.ResponseDeadlineUtc,
                    t.TicketSla.ResolutionDeadlineUtc,
                    t.TicketSla.FirstResponseAtUtc,
                    t.TicketSla.PausedAtUtc,
                    t.TicketSla.TotalPausedMinutes,
                    t.TicketSla.WarningSent,
                    t.TicketSla.IsBreached,
                    t.TicketSla.BreachedAtUtc),
            t.Rating is null
                ? null
                : new TicketRatingDto(t.Rating.Score, t.Rating.Feedback, t.Rating.CreatedAtUtc));
    }
}
