using System.Text.Json;
using ITHelpDesk.Application.DTOs.Common;
using ITHelpDesk.Application.DTOs.Features;
using ITHelpDesk.Application.DTOs.Tickets;
using ITHelpDesk.Domain.Entities;
using ITHelpDesk.Domain.Enums;

namespace ITHelpDesk.Application.Interfaces;

public interface ITicketWorkflowService
{
    bool CanTransition(TicketStatus from, TicketStatus to, IReadOnlyList<string> userRoles, Ticket ticket, string userId);
    void EnsureValidTransition(TicketStatus from, TicketStatus to, IReadOnlyList<string> userRoles, Ticket ticket, string userId);
}

public interface ISlaCalculator
{
    DateTime AddBusinessMinutes(
        DateTime startUtc,
        int businessMinutes,
        IReadOnlyCollection<DateOnly> holidays,
        TimeSpan? workStartLocal = null,
        TimeSpan? workEndLocal = null,
        string? timeZoneId = null);

    int CalculateElapsedBusinessMinutes(
        DateTime startUtc,
        DateTime endUtc,
        IReadOnlyCollection<DateOnly> holidays,
        TimeSpan? workStartLocal = null,
        TimeSpan? workEndLocal = null,
        string? timeZoneId = null);
}

public interface IAssignmentService
{
    Task<ApplicationUser?> AutoAssignAsync(Ticket ticket, string? excludedAgentId = null, CancellationToken ct = default);
    Task AssignManuallyAsync(int ticketId, string agentId, string actorUserId, string? notes, CancellationToken ct = default);
    Task TransferAsync(int ticketId, string fromAgentId, string targetAgentId, string? notes, CancellationToken ct = default);
    Task AcceptAssignmentAsync(int ticketId, string agentId, CancellationToken ct = default);
    Task RejectAssignmentAsync(int ticketId, string agentId, string? reason, CancellationToken ct = default);
}

public interface ITicketService
{
    Task<TicketDetailDto> CreateTicketAsync(string userId, CreateTicketRequest request, CancellationToken ct = default);
    Task<PagedResult<TicketSummaryDto>> GetTicketsAsync(string userId, IReadOnlyList<string> roles, TicketFilterQuery query, CancellationToken ct = default);
    Task<TicketDetailDto> GetTicketByIdAsync(int ticketId, CancellationToken ct = default);
    Task<TicketDetailDto> UpdateTicketAsync(int ticketId, string userId, UpdateTicketRequest request, CancellationToken ct = default);
    Task<TicketDetailDto> ChangeStatusAsync(int ticketId, string userId, IReadOnlyList<string> roles, ChangeTicketStatusRequest request, CancellationToken ct = default);
    Task<TicketDetailDto> CancelTicketAsync(int ticketId, string userId, IReadOnlyList<string> roles, CancelTicketRequest request, CancellationToken ct = default);
    Task<TicketDetailDto> ReopenTicketAsync(int ticketId, string userId, IReadOnlyList<string> roles, ReopenTicketRequest request, CancellationToken ct = default);
    Task<TicketCommentDto> AddCommentAsync(int ticketId, string userId, IReadOnlyList<string> roles, CreateCommentRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<TicketCommentDto>> GetCommentsAsync(int ticketId, IReadOnlyList<string> roles, CancellationToken ct = default);
    Task<IReadOnlyList<TicketHistoryDto>> GetHistoryAsync(int ticketId, CancellationToken ct = default);
    Task<TicketRatingDto> RateTicketAsync(int ticketId, string userId, RateTicketRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<DuplicateTicketSuggestionDto>> FindPotentialDuplicatesAsync(DuplicateCheckQuery query, CancellationToken ct = default);
    Task<TicketDetailDto> LinkParentTicketAsync(int ticketId, int parentTicketId, string actorUserId, CancellationToken ct = default);
}

public interface IFileStorageService
{
    Task<AttachmentDto> SaveAttachmentAsync(
        int ticketId,
        string uploadedById,
        string originalFileName,
        string contentType,
        Stream content,
        long sizeBytes,
        CancellationToken ct = default);

    Task<IReadOnlyList<AttachmentDto>> GetAttachmentsForTicketAsync(int ticketId, CancellationToken ct = default);
    Task<(Stream Content, string ContentType, string FileName)> OpenAttachmentDownloadAsync(int ticketId, int attachmentId, CancellationToken ct = default);
}

public interface INotificationService
{
    Task NotifyAsync(string userId, string title, string message, int? ticketId = null, CancellationToken ct = default);
    Task NotifyRoleAsync(string roleName, string title, string message, int? ticketId = null, CancellationToken ct = default);
    Task<IReadOnlyList<NotificationDto>> GetUserNotificationsAsync(string userId, bool unreadOnly = false, int take = 50, CancellationToken ct = default);
    Task<int> GetUnreadCountAsync(string userId, CancellationToken ct = default);
    Task MarkAsReadAsync(string userId, int notificationId, CancellationToken ct = default);
    Task MarkAllAsReadAsync(string userId, CancellationToken ct = default);
}

public interface IKnowledgeBaseService
{
    Task<IReadOnlyList<KnowledgeArticleDto>> SearchAsync(string? search, int? categoryId, bool publishedOnly = true, CancellationToken ct = default);
    Task<IReadOnlyList<KnowledgeArticleDto>> SuggestForTextAsync(string text, CancellationToken ct = default);
    Task<KnowledgeArticleDto> GetByIdAsync(int id, CancellationToken ct = default);
    Task<KnowledgeArticleDto> CreateAsync(string authorId, SaveKnowledgeArticleRequest request, CancellationToken ct = default);
    Task<KnowledgeArticleDto> UpdateAsync(int id, SaveKnowledgeArticleRequest request, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
    Task<KnowledgeArticleDto> SubmitFeedbackAsync(int id, bool isHelpful, CancellationToken ct = default);
}

public interface IDashboardService
{
    Task<EmployeeDashboardDto> GetEmployeeDashboardAsync(string userId, CancellationToken ct = default);
    Task<AgentDashboardDto> GetAgentDashboardAsync(string agentId, CancellationToken ct = default);
    Task<AdminDashboardDto> GetAdminDashboardAsync(CancellationToken ct = default);
    Task<byte[]> ExportTicketsExcelAsync(CancellationToken ct = default);
    Task<byte[]> ExportTicketsPdfAsync(CancellationToken ct = default);
}

public interface ILookupService
{
    Task<IReadOnlyList<DepartmentDto>> GetDepartmentsAsync(bool activeOnly = true, CancellationToken ct = default);
    Task<DepartmentDto> SaveDepartmentAsync(int? id, SaveDepartmentRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(bool activeOnly = true, CancellationToken ct = default);
    Task<CategoryDto> SaveCategoryAsync(int? id, SaveCategoryRequest request, CancellationToken ct = default);
    Task<SubCategoryDto> SaveSubCategoryAsync(int? id, SaveSubCategoryRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<SlaPolicyDto>> GetSlaPoliciesAsync(CancellationToken ct = default);
    Task<SlaPolicyDto> UpdateSlaPolicyAsync(int id, UpdateSlaPolicyRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<HolidayDto>> GetHolidaysAsync(CancellationToken ct = default);
    Task<HolidayDto> CreateHolidayAsync(CreateHolidayRequest request, CancellationToken ct = default);
    Task DeleteHolidayAsync(int id, CancellationToken ct = default);
}

public interface IAuditLogService
{
    Task<PagedResult<AuditLogDto>> GetAuditLogsAsync(AuditLogFilterQuery query, CancellationToken ct = default);
}

public interface IAiClassifierService
{
    Task<AiClassifyResponse> ClassifyAsync(AiClassifyRequest request, CancellationToken ct = default);
}

public interface IGroqService
{
    Task<JsonElement?> CompleteJsonAsync(
        string systemPrompt,
        string userPrompt,
        CancellationToken ct = default);
}

public interface IAiAssistantService
{
    Task<AiChatResponse> ChatAsync(AiChatRequest request, CancellationToken ct = default);
    Task<AiTicketDraftDto> PrepareTicketAsync(AiPrepareTicketRequest request, CancellationToken ct = default);
    Task<AiChatResponse> FeedbackAsync(AiFeedbackRequest request, CancellationToken ct = default);
}
