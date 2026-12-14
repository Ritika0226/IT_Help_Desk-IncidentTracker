namespace ITHelpDesk.Application.DTOs.Users;

public sealed record CreateUserRequest(
    string FullName,
    string Email,
    string Password,
    string EmployeeId,
    int? DepartmentId,
    string Role
);

public sealed record UpdateUserRequest(
    string FullName,
    string EmployeeId,
    int? DepartmentId,
    bool IsAvailable
);

public sealed record SetUserActiveRequest(
    bool IsActive
);

public sealed record UpdateAgentSkillsRequest(
    IReadOnlyList<int> CategoryIds
);

public sealed record UpdateAvailabilityRequest(
    bool IsAvailable
);

public sealed record UserFilterQuery(
    string? Search = null,
    string? Role = null,
    bool? IsActive = null,
    int? DepartmentId = null,
    int Page = 1,
    int PageSize = 20
);

public sealed record SkillDto(int CategoryId, string CategoryName, int ProficiencyLevel);

public sealed record UserSummaryDto(
    string Id,
    string FullName,
    string Email,
    string EmployeeId,
    int? DepartmentId,
    string? DepartmentName,
    bool IsActive,
    bool IsAvailable,
    IReadOnlyList<string> Roles,
    DateTime CreatedAtUtc
);

public sealed record UserDetailDto(
    string Id,
    string FullName,
    string Email,
    string EmployeeId,
    int? DepartmentId,
    string? DepartmentName,
    bool IsActive,
    bool IsAvailable,
    bool EmailConfirmed,
    IReadOnlyList<string> Roles,
    IReadOnlyList<SkillDto> Skills,
    DateTime CreatedAtUtc,
    DateTime? LastAssignedAtUtc
);
