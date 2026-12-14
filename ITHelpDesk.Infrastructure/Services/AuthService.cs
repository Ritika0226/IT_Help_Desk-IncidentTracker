using ITHelpDesk.Application.DTOs.Auth;
using ITHelpDesk.Application.Exceptions;
using ITHelpDesk.Application.Interfaces;
using ITHelpDesk.Domain.Constants;
using ITHelpDesk.Domain.Entities;
using ITHelpDesk.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ITHelpDesk.Infrastructure.Services;

public sealed class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> users;
    private readonly AppDbContext db;
    private readonly ITokenService tokens;
    private readonly IEmailSender email;
    private readonly IConfiguration config;
    private readonly ILogger<AuthService> log;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        AppDbContext db,
        ITokenService tokenService,
        IEmailSender emailSender,
        IConfiguration configuration,
        ILogger<AuthService> logger)
    {
        users = userManager;
        this.db = db;
        tokens = tokenService;
        email = emailSender;
        config = configuration;
        log = logger;
    }

    public async Task<MessageResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        ValidateAllowedEmailDomain(normalizedEmail);

        if (request.DepartmentId.HasValue)
        {
            var deptExists = await db.Departments.AnyAsync(
                d => d.Id == request.DepartmentId.Value && d.IsActive,
                cancellationToken);
            if (!deptExists)
            {
                throw new BadRequestException("Selected department does not exist or is inactive.");
            }
        }

        var existingUser = await users.FindByEmailAsync(normalizedEmail);
        if (existingUser is not null)
        {
            throw new ConflictException("An account with this email already exists.");
        }

        var user = new ApplicationUser
        {
            UserName = normalizedEmail,
            Email = normalizedEmail,
            FullName = request.FullName.Trim(),
            EmployeeId = request.EmployeeId.Trim(),
            DepartmentId = request.DepartmentId,
            IsActive = true,
            IsAvailable = false,
            EmailConfirmed = false,
            LockoutEnabled = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        var createResult = await users.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            var message = string.Join("; ", createResult.Errors.Select(e => e.Description));
            throw new BadRequestException(message);
        }

        // Self-registration is strictly locked to Employee regardless of any client payload.
        var roleResult = await users.AddToRoleAsync(user, Roles.Employee);
        if (!roleResult.Succeeded)
        {
            await users.DeleteAsync(user);
            throw new BadRequestException("Failed to assign default Employee role.");
        }

        var token = await users.GenerateEmailConfirmationTokenAsync(user);
        var frontendUrl = config["Auth:FrontendBaseUrl"]?.TrimEnd('/') ?? "http://localhost:4200";
        var confirmationLink = $"{frontendUrl}/auth/verify-email?email={Uri.EscapeDataString(normalizedEmail)}&token={Uri.EscapeDataString(token)}";

        await email.SendAsync(
            normalizedEmail,
            "Confirm your ResolveX account",
            $"Verify your email via {confirmationLink} (raw token for Swagger testing: {token})",
            cancellationToken);

        log.LogInformation("User {UserId} registered with Employee role.", user.Id);

        return new MessageResponse("Registration successful. Please confirm your email address before logging in.");
    }

    public async Task<MessageResponse> ConfirmEmailAsync(ConfirmEmailRequest request, CancellationToken cancellationToken = default)
    {
        var user = await users.FindByEmailAsync(request.Email.Trim());
        if (user is null)
        {
            throw new BadRequestException("Invalid email confirmation request.");
        }

        if (user.EmailConfirmed)
        {
            return new MessageResponse("Email is already confirmed.");
        }

        var result = await users.ConfirmEmailAsync(user, request.Token);
        if (!result.Succeeded)
        {
            throw new BadRequestException("Invalid or expired email confirmation token.");
        }

        log.LogInformation("Email confirmed for user {UserId}.", user.Id);
        return new MessageResponse("Email confirmed successfully. You can now log in.");
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var user = await users.FindByEmailAsync(request.Email.Trim());
        if (user is null)
        {
            throw new UnauthorizedException("Invalid email or password.");
        }

        if (!user.IsActive)
        {
            throw new ForbiddenException("Your account is deactivated. Please contact an administrator.");
        }

        if (await users.IsLockedOutAsync(user))
        {
            log.LogWarning("Locked-out login attempt for user {UserId}.", user.Id);
            throw new AccountLockedException("Account is temporarily locked due to repeated failed login attempts. Try again later.");
        }

        var passwordValid = await users.CheckPasswordAsync(user, request.Password);
        if (!passwordValid)
        {
            await users.AccessFailedAsync(user);

            if (await users.IsLockedOutAsync(user))
            {
                log.LogWarning("User {UserId} locked out after failed login attempts.", user.Id);
                throw new AccountLockedException("Account has been locked due to repeated failed login attempts. Try again later.");
            }

            throw new UnauthorizedException("Invalid email or password.");
        }

        if (!user.EmailConfirmed)
        {
            throw new UnauthorizedException("Please confirm your email address before logging in.");
        }

        await users.ResetAccessFailedCountAsync(user);

        var roles = (await users.GetRolesAsync(user)).ToList();
        var (token, expiresAtUtc) = tokens.GenerateAccessToken(user, roles);

        log.LogInformation("User {UserId} logged in successfully.", user.Id);

        return new AuthResponse(
            AccessToken: token,
            ExpiresAtUtc: expiresAtUtc,
            UserId: user.Id,
            Email: user.Email ?? string.Empty,
            FullName: user.FullName,
            Roles: roles);
    }

    public async Task<MessageResponse> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default)
    {
        const string genericMessage = "If an account with that email exists, password reset instructions have been sent.";

        var user = await users.FindByEmailAsync(request.Email.Trim());
        if (user is null || !user.IsActive || !user.EmailConfirmed)
        {
            return new MessageResponse(genericMessage);
        }

        var token = await users.GeneratePasswordResetTokenAsync(user);
        var frontendUrl = config["Auth:FrontendBaseUrl"]?.TrimEnd('/') ?? "http://localhost:4200";
        var resetLink = $"{frontendUrl}/auth/reset-password?email={Uri.EscapeDataString(user.Email!)}&token={Uri.EscapeDataString(token)}";

        await email.SendAsync(
            user.Email!,
            "Reset your ResolveX password",
            $"Reset your password via {resetLink} (raw token for Swagger testing: {token})",
            cancellationToken);

        return new MessageResponse(genericMessage);
    }

    public async Task<MessageResponse> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default)
    {
        var user = await users.FindByEmailAsync(request.Email.Trim());
        if (user is null)
        {
            throw new BadRequestException("Invalid password reset request.");
        }

        var result = await users.ResetPasswordAsync(user, request.Token, request.NewPassword);
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            throw new BadRequestException(errors);
        }

        await users.SetLockoutEndDateAsync(user, null);
        await users.ResetAccessFailedCountAsync(user);

        log.LogInformation("Password reset completed for user {UserId}.", user.Id);
        return new MessageResponse("Password has been reset successfully.");
    }

    public async Task<MessageResponse> ChangePasswordAsync(string userId, ChangePasswordRequest request, CancellationToken cancellationToken = default)
    {
        var user = await users.FindByIdAsync(userId)
            ?? throw new NotFoundException("User not found.");

        var result = await users.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            throw new BadRequestException(errors);
        }

        log.LogInformation("Password changed for user {UserId}.", user.Id);
        return new MessageResponse("Password changed successfully.");
    }

    private void ValidateAllowedEmailDomain(string email)
    {
        var allowedDomains = config.GetSection("Auth:AllowedEmailDomains").Get<string[]>();
        if (allowedDomains is null || allowedDomains.Length == 0)
        {
            return;
        }

        var atIndex = email.LastIndexOf('@');
        if (atIndex < 0 || atIndex == email.Length - 1)
        {
            throw new BadRequestException("Invalid email address format.");
        }

        var domain = email[(atIndex + 1)..];
        var isAllowed = allowedDomains.Any(d => d.Trim().Equals(domain, StringComparison.OrdinalIgnoreCase));
        if (!isAllowed)
        {
            throw new BadRequestException($"Registration is restricted to approved company email domains ({string.Join(", ", allowedDomains)}).");
        }
    }
}
