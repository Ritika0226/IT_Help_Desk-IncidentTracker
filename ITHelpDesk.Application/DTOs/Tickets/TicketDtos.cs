using ITHelpDesk.Domain.Enums;

namespace ITHelpDesk.Application.DTOs.Tickets;

public sealed record CreateTicketRequest(
    string Title,
    string Description,
    TicketPriority Priority,
    int CategoryId,
    int? SubCategoryId,
    int? DepartmentId
);

public sealed record UpdateTicketRequest(
    string Title,
    string Description,
    TicketPriority Priority,
    int CategoryId,
    int? SubCategoryId,
    int RowVersion
);

public sealed record ChangeTicketStatusRequest(
    TicketStatus NewStatus,
    string? Reason,
    int RowVersion
);

public sealed record CancelTicketRequest(string? Reason);
public sealed record ReopenTicketRequest(string? Reason);
public sealed record AssignTicketRequest(string AgentId, string? Notes);
public sealed record TransferTicketRequest(string TargetAgentId, string? Notes);
public sealed record RejectAssignmentRequest(string? Reason);
public sealed record LinkParentTicketRequest(int ParentTicketId);

public sealed record CreateCommentRequest(string Content, bool IsInternal);
public sealed record RateTicketRequest(int Score, string? Feedback);

public sealed record TicketFilterQuery(
    TicketStatus? Status = null,
    TicketPriority? Priority = null,
    int? CategoryId = null,
    string? AssignedToId = null,
    bool? UnassignedOnly = null,
    DateTime? FromUtc = null,
    DateTime? ToUtc = null,
    string? Search = null,
    string SortBy = "createdAtUtc",
    string SortDir = "desc",
    int Page = 1,
    int PageSize = 20,
    bool ActiveOnly = false
);

public sealed record DuplicateCheckQuery(
    int CategoryId,
    int? DepartmentId,
    string Title,
    string Description
);

public sealed record DuplicateTicketSuggestionDto(
    int TicketId,
    string TicketNumber,
    string Title,
    TicketStatus Status,
    double SimilarityScore,
    DateTime CreatedAtUtc
);

public sealed record TicketSlaDto(
    DateTime ResponseDeadlineUtc,
    DateTime ResolutionDeadlineUtc,
    DateTime? FirstResponseAtUtc,
    DateTime? PausedAtUtc,
    int TotalPausedMinutes,
    bool WarningSent,
    bool IsBreached,
    DateTime? BreachedAtUtc
);

public sealed record TicketCommentDto(
    int Id,
    string AuthorId,
    string AuthorName,
    string Content,
    bool IsInternal,
    DateTime CreatedAtUtc
);

public sealed record TicketHistoryDto(
    int Id,
    string ChangedById,
    string ChangedByName,
    string Action,
    string? OldValue,
    string? NewValue,
    DateTime TimestampUtc
);

public sealed record AttachmentDto(
    int Id,
    string OriginalFileName,
    string ContentType,
    long SizeBytes,
    string UploadedByName,
    DateTime UploadedAtUtc
);

public sealed record TicketRatingDto(
    int Score,
    string? Feedback,
    DateTime CreatedAtUtc
);

public sealed record TicketSummaryDto(
    int Id,
    string TicketNumber,
    string Title,
    TicketPriority Priority,
    TicketStatus Status,
    int CategoryId,
    string CategoryName,
    string? SubCategoryName,
    int? DepartmentId,
    string? DepartmentName,
    string CreatedById,
    string CreatedByName,
    string? AssignedToId,
    string? AssignedToName,
    int EscalationLevel,
    bool IsSlaBreached,
    DateTime? ResolutionDeadlineUtc,
    DateTime CreatedAtUtc,
    DateTime? ResolvedAtUtc,
    int RowVersion
);

public sealed record TicketDetailDto(
    int Id,
    string TicketNumber,
    string Title,
    string Description,
    TicketPriority Priority,
    TicketStatus Status,
    int CategoryId,
    string CategoryName,
    int? SubCategoryId,
    string? SubCategoryName,
    int? DepartmentId,
    string? DepartmentName,
    string CreatedById,
    string CreatedByName,
    string? AssignedToId,
    string? AssignedToName,
    int? ParentTicketId,
    string? ParentTicketNumber,
    int EscalationLevel,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc,
    DateTime? ResolvedAtUtc,
    DateTime? ClosedAtUtc,
    int RowVersion,
    TicketSlaDto? Sla,
    TicketRatingDto? Rating
);
