using ITHelpDesk.Application.DTOs.Common;
using ITHelpDesk.Application.DTOs.Users;
using ITHelpDesk.Application.Exceptions;
using ITHelpDesk.Application.Interfaces;
using ITHelpDesk.Domain.Constants;
using ITHelpDesk.Domain.Entities;
using ITHelpDesk.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ITHelpDesk.Infrastructure.Services;

public sealed class UserService : IUserService
{
    private readonly UserManager<ApplicationUser> users;
    private readonly AppDbContext db;
    private readonly ILogger<UserService> log;

    public UserService(
        UserManager<ApplicationUser> userManager,
        AppDbContext db,
        ILogger<UserService> logger)
    {
        users = userManager;
        this.db = db;
        log = logger;
    }

    public async Task<UserDetailDto> CreateUserAsync(
        string creatorUserId,
        IReadOnlyList<string> creatorRoles,
        CreateUserRequest request,
        CancellationToken cancellationToken = default)
    {
        var canonicalRole = Roles.All.FirstOrDefault(r => r.Equals(request.Role.Trim(), StringComparison.OrdinalIgnoreCase))
            ?? throw new BadRequestException("Invalid role specified.");

        EnsureRoleCreationAllowed(creatorRoles, canonicalRole);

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

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var existing = await users.FindByEmailAsync(normalizedEmail);
        if (existing is not null)
        {
            throw new ConflictException("A user with this email already exists.");
        }

        var user = new ApplicationUser
        {
            UserName = normalizedEmail,
            Email = normalizedEmail,
            FullName = request.FullName.Trim(),
            EmployeeId = request.EmployeeId.Trim(),
            DepartmentId = request.DepartmentId,
            IsActive = true,
            IsAvailable = canonicalRole == Roles.SupportAgent,
            EmailConfirmed = true,
            LockoutEnabled = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        var createResult = await users.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            throw new BadRequestException(string.Join("; ", createResult.Errors.Select(e => e.Description)));
        }

        var roleResult = await users.AddToRoleAsync(user, canonicalRole);
        if (!roleResult.Succeeded)
        {
            await users.DeleteAsync(user);
            throw new BadRequestException("Failed to assign role to the created user.");
        }

        log.LogInformation("Actor {ActorId} created user {TargetUserId} with role {Role}.", creatorUserId, user.Id, canonicalRole);

        return await GetUserByIdAsync(user.Id, cancellationToken);
    }

    public async Task<PagedResult<UserSummaryDto>> GetUsersAsync(UserFilterQuery query, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var usersQuery = db.Users
            .AsNoTracking()
            .Include(u => u.Department)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            usersQuery = usersQuery.Where(u =>
                u.FullName.ToLower().Contains(term) ||
                (u.Email != null && u.Email.ToLower().Contains(term)) ||
                u.EmployeeId.ToLower().Contains(term));
        }

        if (query.IsActive.HasValue)
        {
            usersQuery = usersQuery.Where(u => u.IsActive == query.IsActive.Value);
        }

        if (query.DepartmentId.HasValue)
        {
            usersQuery = usersQuery.Where(u => u.DepartmentId == query.DepartmentId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Role))
        {
            var roleUsers = await users.GetUsersInRoleAsync(query.Role.Trim());
            var roleUserIds = roleUsers.Select(u => u.Id).ToHashSet();
            usersQuery = usersQuery.Where(u => roleUserIds.Contains(u.Id));
        }

        var totalCount = await usersQuery.CountAsync(cancellationToken);

        var rows = await usersQuery
            .OrderByDescending(u => u.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var userIds = rows.Select(u => u.Id).ToList();
        var rolesByUser = await LoadRolesByUserIdsAsync(userIds, cancellationToken);

        var items = rows.Select(u => new UserSummaryDto(
            Id: u.Id,
            FullName: u.FullName,
            Email: u.Email ?? string.Empty,
            EmployeeId: u.EmployeeId,
            DepartmentId: u.DepartmentId,
            DepartmentName: u.Department?.Name,
            IsActive: u.IsActive,
            IsAvailable: u.IsAvailable,
            Roles: rolesByUser.GetValueOrDefault(u.Id, []),
            CreatedAtUtc: u.CreatedAtUtc)).ToList();

        return new PagedResult<UserSummaryDto>(items, totalCount, page, pageSize);
    }

    public async Task<UserDetailDto> GetUserByIdAsync(string userId, CancellationToken cancellationToken = default)
    {
        var user = await db.Users
            .AsNoTracking()
            .Include(u => u.Department)
            .Include(u => u.AgentSkills)
                .ThenInclude(s => s.Category)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException("User not found.");

        var roles = (await users.GetRolesAsync(user)).ToList();
        var skills = user.AgentSkills
            .OrderBy(s => s.Category.Name)
            .Select(s => new SkillDto(s.CategoryId, s.Category.Name, s.ProficiencyLevel))
            .ToList();

        return new UserDetailDto(
            Id: user.Id,
            FullName: user.FullName,
            Email: user.Email ?? string.Empty,
            EmployeeId: user.EmployeeId,
            DepartmentId: user.DepartmentId,
            DepartmentName: user.Department?.Name,
            IsActive: user.IsActive,
            IsAvailable: user.IsAvailable,
            EmailConfirmed: user.EmailConfirmed,
            Roles: roles,
            Skills: skills,
            CreatedAtUtc: user.CreatedAtUtc,
            LastAssignedAtUtc: user.LastAssignedAtUtc);
    }

    public async Task<UserDetailDto> UpdateUserAsync(string userId, UpdateUserRequest request, CancellationToken cancellationToken = default)
    {
        var user = await users.FindByIdAsync(userId)
            ?? throw new NotFoundException("User not found.");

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

        user.FullName = request.FullName.Trim();
        user.EmployeeId = request.EmployeeId.Trim();
        user.DepartmentId = request.DepartmentId;
        user.IsAvailable = request.IsAvailable;

        var result = await users.UpdateAsync(user);
        if (!result.Succeeded)
        {
            throw new BadRequestException(string.Join("; ", result.Errors.Select(e => e.Description)));
        }

        log.LogInformation("User {UserId} updated.", userId);
        return await GetUserByIdAsync(userId, cancellationToken);
    }

    public async Task<UserSummaryDto> SetUserActiveAsync(
        string actorUserId,
        string targetUserId,
        SetUserActiveRequest request,
        CancellationToken cancellationToken = default)
    {
        if (actorUserId == targetUserId && !request.IsActive)
        {
            throw new ForbiddenException("You cannot deactivate your own account.");
        }

        var user = await db.Users
            .Include(u => u.Department)
            .FirstOrDefaultAsync(u => u.Id == targetUserId, cancellationToken)
            ?? throw new NotFoundException("User not found.");

        var roles = (await users.GetRolesAsync(user)).ToList();
        if (roles.Contains(Roles.SuperAdmin) && !request.IsActive)
        {
            throw new ForbiddenException("SuperAdmin accounts cannot be deactivated.");
        }

        user.IsActive = request.IsActive;
        if (!request.IsActive)
        {
            user.IsAvailable = false;
        }

        var result = await users.UpdateAsync(user);
        if (!result.Succeeded)
        {
            throw new BadRequestException(string.Join("; ", result.Errors.Select(e => e.Description)));
        }

        log.LogInformation("Actor {ActorId} set IsActive={IsActive} for user {TargetUserId}.", actorUserId, request.IsActive, targetUserId);

        return new UserSummaryDto(
            Id: user.Id,
            FullName: user.FullName,
            Email: user.Email ?? string.Empty,
            EmployeeId: user.EmployeeId,
            DepartmentId: user.DepartmentId,
            DepartmentName: user.Department?.Name,
            IsActive: user.IsActive,
            IsAvailable: user.IsAvailable,
            Roles: roles,
            CreatedAtUtc: user.CreatedAtUtc);
    }

    public async Task<UserDetailDto> UpdateAgentSkillsAsync(
        string targetUserId,
        UpdateAgentSkillsRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await users.FindByIdAsync(targetUserId)
            ?? throw new NotFoundException("User not found.");

        if (!await users.IsInRoleAsync(user, Roles.SupportAgent))
        {
            throw new BadRequestException("Skills can only be assigned to SupportAgent users.");
        }

        var distinctCategoryIds = request.CategoryIds.Distinct().ToList();
        if (distinctCategoryIds.Count > 0)
        {
            var validCount = await db.Categories.CountAsync(
                c => distinctCategoryIds.Contains(c.Id) && c.IsActive,
                cancellationToken);
            if (validCount != distinctCategoryIds.Count)
            {
                throw new BadRequestException("One or more specified categories do not exist or are inactive.");
            }
        }

        var existingSkills = await db.AgentSkills
            .Where(s => s.AgentId == targetUserId)
            .ToListAsync(cancellationToken);

        db.AgentSkills.RemoveRange(existingSkills);

        var newSkills = distinctCategoryIds.Select(categoryId => new AgentSkill
        {
            AgentId = targetUserId,
            CategoryId = categoryId,
            ProficiencyLevel = 1,
            CreatedAtUtc = DateTime.UtcNow
        });

        await db.AgentSkills.AddRangeAsync(newSkills, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        log.LogInformation("Updated {Count} skills for agent {AgentId}.", distinctCategoryIds.Count, targetUserId);
        return await GetUserByIdAsync(targetUserId, cancellationToken);
    }

    public async Task<UserSummaryDto> UpdateAvailabilityAsync(
        string targetUserId,
        UpdateAvailabilityRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await db.Users
            .Include(u => u.Department)
            .FirstOrDefaultAsync(u => u.Id == targetUserId, cancellationToken)
            ?? throw new NotFoundException("User not found.");

        if (!user.IsActive)
        {
            throw new BadRequestException("Deactivated users cannot change availability.");
        }

        var roles = (await users.GetRolesAsync(user)).ToList();
        if (!roles.Contains(Roles.SupportAgent))
        {
            throw new BadRequestException("Availability status only applies to SupportAgent users.");
        }

        user.IsAvailable = request.IsAvailable;
        await users.UpdateAsync(user);

        log.LogInformation("Availability updated to {IsAvailable} for agent {AgentId}.", request.IsAvailable, targetUserId);

        return new UserSummaryDto(
            Id: user.Id,
            FullName: user.FullName,
            Email: user.Email ?? string.Empty,
            EmployeeId: user.EmployeeId,
            DepartmentId: user.DepartmentId,
            DepartmentName: user.Department?.Name,
            IsActive: user.IsActive,
            IsAvailable: user.IsAvailable,
            Roles: roles,
            CreatedAtUtc: user.CreatedAtUtc);
    }

    private static void EnsureRoleCreationAllowed(IReadOnlyList<string> creatorRoles, string targetRole)
    {
        if (targetRole == Roles.SuperAdmin)
        {
            throw new ForbiddenException("SuperAdmin accounts cannot be created via the API.");
        }

        if (creatorRoles.Contains(Roles.SuperAdmin))
        {
            if (targetRole != Roles.ITAdmin)
            {
                throw new ForbiddenException("SuperAdmin can only create ITAdmin users.");
            }
            return;
        }

        if (creatorRoles.Contains(Roles.ITAdmin))
        {
            if (targetRole is not (Roles.SupportManager or Roles.SupportAgent or Roles.Employee))
            {
                throw new ForbiddenException("ITAdmin can only create SupportManager, SupportAgent, or Employee users.");
            }
            return;
        }

        throw new ForbiddenException("You do not have permission to create users.");
    }

    private async Task<Dictionary<string, IReadOnlyList<string>>> LoadRolesByUserIdsAsync(
        IReadOnlyCollection<string> userIds,
        CancellationToken cancellationToken)
    {
        if (userIds.Count == 0)
        {
            return new Dictionary<string, IReadOnlyList<string>>();
        }

        var pairs = await (
            from ur in db.UserRoles
            join r in db.Roles on ur.RoleId equals r.Id
            where userIds.Contains(ur.UserId)
            select new { ur.UserId, RoleName = r.Name! }
        ).ToListAsync(cancellationToken);

        return pairs
            .GroupBy(x => x.UserId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<string>)g.Select(x => x.RoleName).ToList());
    }
}
