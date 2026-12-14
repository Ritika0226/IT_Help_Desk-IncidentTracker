using ITHelpDesk.Domain.Enums;

namespace ITHelpDesk.Application.DTOs.Features;

public sealed record NotificationDto(
    int Id,
    int? TicketId,
    string Title,
    string Message,
    bool IsRead,
    DateTime CreatedAtUtc,
    DateTime? ReadAtUtc
);

public sealed record UnreadNotificationCountDto(int UnreadCount);

public sealed record KnowledgeArticleDto(
    int Id,
    string Title,
    string Content,
    string Keywords,
    int? CategoryId,
    string? CategoryName,
    string AuthorName,
    bool IsPublished,
    int HelpfulCount,
    int NotHelpfulCount,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc
);

public sealed record SaveKnowledgeArticleRequest(
    string Title,
    string Content,
    string Keywords,
    int? CategoryId,
    bool IsPublished
);

public sealed record ArticleFeedbackRequest(bool IsHelpful);

public sealed record AiClassifyRequest(string Title, string Description);

public sealed record AiClassifyResponse(
    int? SuggestedCategoryId,
    string SuggestedCategoryName,
    int? SuggestedSubCategoryId,
    string? SuggestedSubCategoryName,
    TicketPriority SuggestedPriority,
    double Confidence,
    IReadOnlyList<string> TroubleshootingTips,
    string Provider
);

public sealed record AiChatMessageDto(
    string Role,
    string Content);

public sealed record AiChatRequest(
    string Message,
    IReadOnlyList<AiChatMessageDto> Conversation);

public sealed record AiPrepareTicketRequest(
    IReadOnlyList<AiChatMessageDto> Conversation,
    string? IssueSummary);

public sealed record AiFeedbackRequest(
    IReadOnlyList<AiChatMessageDto> Conversation,
    bool IsResolved,
    string? IssueSummary);

public sealed record AiTicketDraftDto(
    string Title,
    string Description,
    int CategoryId,
    string CategoryName,
    int? SubCategoryId,
    string? SubCategoryName,
    TicketPriority Priority,
    string ProbableCause,
    IReadOnlyList<string> TroubleshootingSteps,
    IReadOnlyList<string> AttemptedSteps);

public sealed record AiChatResponse(
    string Message,
    string? FollowUpQuestion,
    IReadOnlyList<string> SuggestedQuestions,
    IReadOnlyList<string> TroubleshootingSteps,
    string? ProbableCause,
    bool IsResolved,
    bool ReadyForTicket,
    AiTicketDraftDto? TicketDraft,
    string Provider);

public sealed record DepartmentDto(int Id, string Name, string? Description, bool IsActive);
public sealed record SaveDepartmentRequest(string Name, string? Description, bool IsActive);

public sealed record SubCategoryDto(int Id, string Name, string? Description, int CategoryId, bool IsActive);
public sealed record CategoryDto(int Id, string Name, string? Description, bool IsActive, IReadOnlyList<SubCategoryDto> SubCategories);
public sealed record SaveCategoryRequest(string Name, string? Description, bool IsActive);
public sealed record SaveSubCategoryRequest(int CategoryId, string Name, string? Description, bool IsActive);

public sealed record SlaPolicyDto(int Id, TicketPriority Priority, int ResponseTimeMinutes, int ResolutionTimeMinutes, bool IsActive);
public sealed record UpdateSlaPolicyRequest(int ResponseTimeMinutes, int ResolutionTimeMinutes, bool IsActive);

public sealed record HolidayDto(int Id, string Name, DateOnly Date, bool IsRecurring);
public sealed record CreateHolidayRequest(string Name, DateOnly Date, bool IsRecurring);

public sealed record AuditLogDto(
    long Id,
    string? UserId,
    string Action,
    string EntityType,
    string EntityId,
    string? OldValue,
    string? NewValue,
    DateTime TimestampUtc,
    string? IpAddress
);

public sealed record AuditLogFilterQuery(
    string? EntityType = null,
    string? EntityId = null,
    string? UserId = null,
    string? Action = null,
    DateTime? FromUtc = null,
    DateTime? ToUtc = null,
    int Page = 1,
    int PageSize = 25
);

public sealed record EmployeeDashboardDto(
    int TotalTickets,
    int OpenTickets,
    int InProgressTickets,
    int ResolvedTickets,
    int ClosedTickets
);

public sealed record AgentDashboardDto(
    int AssignedActiveCount,
    int OverdueCount,
    int CriticalAssignedCount,
    int UnassignedQueueCount,
    int ResolvedByMeCount,
    double AverageResolutionHours
);

public sealed record LabelCountDto(string Label, int Count);
public sealed record MonthlyTrendDto(string Month, int CreatedCount, int ResolvedCount);
public sealed record AgentPerformanceDto(string AgentId, string AgentName, int ActiveCount, int ResolvedCount, int BreachedCount);

public sealed record AdminDashboardDto(
    int TotalTickets,
    int OpenTickets,
    int ResolvedTickets,
    int BreachedTickets,
    double SlaCompliancePercent,
    double AverageFirstResponseMinutes,
    double AverageResolutionHours,
    double ReopenedPercent,
    IReadOnlyList<LabelCountDto> ByStatus,
    IReadOnlyList<LabelCountDto> ByPriority,
    IReadOnlyList<LabelCountDto> ByDepartment,
    IReadOnlyList<LabelCountDto> ByCategory,
    IReadOnlyList<AgentPerformanceDto> AgentWorkload,
    IReadOnlyList<MonthlyTrendDto> MonthlyTrend
);
