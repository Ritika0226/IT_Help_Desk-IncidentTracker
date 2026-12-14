using ITHelpDesk.Application.DTOs.Auth;
using ITHelpDesk.Application.DTOs.Common;
using ITHelpDesk.Application.DTOs.Users;
using ITHelpDesk.Domain.Entities;

namespace ITHelpDesk.Application.Interfaces;

public interface IEmailSender
{
    Task SendAsync(string toEmail, string subject, string body, CancellationToken cancellationToken = default);
}

public interface ITokenService
{
    (string Token, DateTime ExpiresAtUtc) GenerateAccessToken(ApplicationUser user, IReadOnlyList<string> roles);
}

public interface IAuthService
{
    Task<MessageResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);
    Task<MessageResponse> ConfirmEmailAsync(ConfirmEmailRequest request, CancellationToken cancellationToken = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task<MessageResponse> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default);
    Task<MessageResponse> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default);
    Task<MessageResponse> ChangePasswordAsync(string userId, ChangePasswordRequest request, CancellationToken cancellationToken = default);
}

public interface IUserService
{
    Task<UserDetailDto> CreateUserAsync(string creatorUserId, IReadOnlyList<string> creatorRoles, CreateUserRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<UserSummaryDto>> GetUsersAsync(UserFilterQuery query, CancellationToken cancellationToken = default);
    Task<UserDetailDto> GetUserByIdAsync(string userId, CancellationToken cancellationToken = default);
    Task<UserDetailDto> UpdateUserAsync(string userId, UpdateUserRequest request, CancellationToken cancellationToken = default);
    Task<UserSummaryDto> SetUserActiveAsync(string actorUserId, string targetUserId, SetUserActiveRequest request, CancellationToken cancellationToken = default);
    Task<UserDetailDto> UpdateAgentSkillsAsync(string targetUserId, UpdateAgentSkillsRequest request, CancellationToken cancellationToken = default);
    Task<UserSummaryDto> UpdateAvailabilityAsync(string targetUserId, UpdateAvailabilityRequest request, CancellationToken cancellationToken = default);
}
