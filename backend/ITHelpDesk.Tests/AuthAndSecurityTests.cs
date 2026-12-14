using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using ITHelpDesk.Application.DTOs.Auth;
using ITHelpDesk.Application.Validators;
using ITHelpDesk.Domain.Constants;
using ITHelpDesk.Domain.Entities;
using ITHelpDesk.Infrastructure.Services;
using Microsoft.Extensions.Configuration;

namespace ITHelpDesk.Tests;

public class AuthAndSecurityTests
{
    [Fact]
    public void RegisterRequest_ShouldNotContainRoleProperty()
    {
        var roleProp = typeof(RegisterRequest).GetProperty("Role");
        Assert.Null(roleProp);
    }

    [Fact]
    public void JwtTokenService_GenerateAccessToken_IncludesExpectedClaimsAndExpiry()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = "ITHelpDesk.API",
                ["Jwt:Audience"] = "ITHelpDesk.Client",
                ["Jwt:Key"] = "SuperSecretTestSigningKey_AtLeast32Chars!",
                ["Jwt:ExpiryMinutes"] = "30"
            })
            .Build();

        var sut = new JwtTokenService(config);
        var user = new ApplicationUser
        {
            Id = "user-123",
            Email = "emp@company.com",
            FullName = "Test Employee"
        };

        var (token, expiresAtUtc) = sut.GenerateAccessToken(user, [Roles.Employee]);

        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(token);

        Assert.Equal("user-123", jwt.Subject);
        Assert.Contains(jwt.Claims, c => c.Type == ClaimTypes.Role && c.Value == Roles.Employee);
        Assert.Contains(jwt.Claims, c => c.Type == JwtRegisteredClaimNames.Email && c.Value == "emp@company.com");
        Assert.InRange((expiresAtUtc - DateTime.UtcNow).TotalMinutes, 28, 31);
    }

    [Fact]
    public void JwtTokenService_ShortKey_ThrowsInvalidOperationException()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = "ITHelpDesk.API",
                ["Jwt:Audience"] = "ITHelpDesk.Client",
                ["Jwt:Key"] = "too-short"
            })
            .Build();

        var sut = new JwtTokenService(config);
        var user = new ApplicationUser { Id = "u1", Email = "u1@company.com", FullName = "User" };

        Assert.Throws<InvalidOperationException>(() => sut.GenerateAccessToken(user, [Roles.Employee]));
    }

    [Fact]
    public void RegisterRequestValidator_WeakPassword_FailsValidation()
    {
        var validator = new RegisterRequestValidator();
        var request = new RegisterRequest("Test User", "user@company.com", "short", "EMP-1", null);

        var result = validator.Validate(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterRequest.Password));
    }

    [Fact]
    public void RegisterRequestValidator_StrongPassword_PassesValidation()
    {
        var validator = new RegisterRequestValidator();
        var request = new RegisterRequest("Test User", "user@company.com", "StrongPass!2026", "EMP-1", null);

        var result = validator.Validate(request);

        Assert.True(result.IsValid);
    }
}
