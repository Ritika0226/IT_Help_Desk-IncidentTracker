namespace ITHelpDesk.Application.DTOs.Auth;

// Intentionally omits any Role property so self-registration always assigns Employee.
public sealed record RegisterRequest(
    string FullName,
    string Email,
    string Password,
    string EmployeeId,
    int? DepartmentId
);

public sealed record ConfirmEmailRequest(
    string Email,
    string Token
);

public sealed record LoginRequest(
    string Email,
    string Password
);

public sealed record ForgotPasswordRequest(
    string Email
);

public sealed record ResetPasswordRequest(
    string Email,
    string Token,
    string NewPassword
);

public sealed record ChangePasswordRequest(
    string CurrentPassword,
    string NewPassword
);

public sealed record AuthResponse(
    string AccessToken,
    DateTime ExpiresAtUtc,
    string UserId,
    string Email,
    string FullName,
    IReadOnlyList<string> Roles
);

public sealed record MessageResponse(string Message);
