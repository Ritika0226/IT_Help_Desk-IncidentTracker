using ITHelpDesk.Application.DTOs.Users;
using ITHelpDesk.Application.Exceptions;
using ITHelpDesk.Domain.Constants;
using ITHelpDesk.Domain.Entities;
using ITHelpDesk.Infrastructure.Data;
using ITHelpDesk.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace ITHelpDesk.Tests;

public class UserRoleHierarchyTests : IDisposable
{
    private readonly AppDbContext db;
    private readonly UserManager<ApplicationUser> users;
    private readonly RoleManager<IdentityRole> roles;
    private readonly UserService _sut;

    public UserRoleHierarchyTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        db = new AppDbContext(options);

        var roleStore = new RoleStore<IdentityRole>(db);
        roles = new RoleManager<IdentityRole>(
            roleStore,
            [new RoleValidator<IdentityRole>()],
            new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            NullLogger<RoleManager<IdentityRole>>.Instance);

        var userStore = new UserStore<ApplicationUser>(db);
        users = new UserManager<ApplicationUser>(
            userStore,
            Options.Create(new IdentityOptions()),
            new PasswordHasher<ApplicationUser>(),
            [new UserValidator<ApplicationUser>()],
            [new PasswordValidator<ApplicationUser>()],
            new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            null!,
            NullLogger<UserManager<ApplicationUser>>.Instance);

        foreach (var role in Roles.All)
        {
            roles.CreateAsync(new IdentityRole(role)).GetAwaiter().GetResult();
        }

        _sut = new UserService(users, db, NullLogger<UserService>.Instance);
    }

    [Theory]
    [InlineData(Roles.SuperAdmin, Roles.SuperAdmin)]
    [InlineData(Roles.SuperAdmin, Roles.Employee)]
    [InlineData(Roles.SuperAdmin, Roles.SupportAgent)]
    [InlineData(Roles.ITAdmin, Roles.SuperAdmin)]
    [InlineData(Roles.ITAdmin, Roles.ITAdmin)]
    [InlineData(Roles.SupportManager, Roles.Employee)]
    [InlineData(Roles.Employee, Roles.Employee)]
    public async Task CreateUserAsync_DisallowedRoleCreation_ThrowsForbidden(string creatorRole, string targetRole)
    {
        var request = new CreateUserRequest(
            "Test User",
            "target@company.com",
            "StrongPass!2026",
            "EMP-99",
            null,
            targetRole);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _sut.CreateUserAsync("actor-1", [creatorRole], request));
    }

    [Fact]
    public async Task CreateUserAsync_SuperAdminCreatesITAdmin_Succeeds()
    {
        var request = new CreateUserRequest(
            "IT Admin User",
            "itadmin@company.com",
            "StrongPass!2026",
            "EMP-10",
            null,
            Roles.ITAdmin);

        var created = await _sut.CreateUserAsync("super-1", [Roles.SuperAdmin], request);

        Assert.Contains(Roles.ITAdmin, created.Roles);
        Assert.Equal("itadmin@company.com", created.Email);
    }

    [Theory]
    [InlineData(Roles.SupportManager)]
    [InlineData(Roles.SupportAgent)]
    [InlineData(Roles.Employee)]
    public async Task CreateUserAsync_ITAdminCreatesAllowedRoles_Succeeds(string targetRole)
    {
        var request = new CreateUserRequest(
            "Staff User",
            $"{targetRole.ToLowerInvariant()}@company.com",
            "StrongPass!2026",
            "EMP-20",
            null,
            targetRole);

        var created = await _sut.CreateUserAsync("itadmin-1", [Roles.ITAdmin], request);

        Assert.Contains(targetRole, created.Roles);
    }

    public void Dispose()
    {
        users.Dispose();
        roles.Dispose();
        db.Dispose();
    }
}
