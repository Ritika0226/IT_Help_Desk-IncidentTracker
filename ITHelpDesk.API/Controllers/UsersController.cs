using System.Security.Claims;
using ITHelpDesk.Application.DTOs.Common;
using ITHelpDesk.Application.DTOs.Users;
using ITHelpDesk.Application.Interfaces;
using ITHelpDesk.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ITHelpDesk.API.Controllers;

[ApiController]
[Route("api/users")]
[Authorize]
[EnableRateLimiting("api")]
public sealed class UsersController : ControllerBase
{
    private readonly IUserService users;

    public UsersController(IUserService userService)
    {
        users = userService;
    }

    [HttpPost]
    [Authorize(Policy = "CanCreateUsers")]
    [ProducesResponseType(typeof(UserDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<UserDetailDto>> CreateUser([FromBody] CreateUserRequest request, CancellationToken ct)
    {
        var creatorId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var creatorRoles = User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();

        var created = await users.CreateUserAsync(creatorId, creatorRoles, request, ct);
        return CreatedAtAction(nameof(GetUserById), new { id = created.Id }, created);
    }

    [HttpGet]
    [Authorize(Policy = "CanViewUsers")]
    [ProducesResponseType(typeof(PagedResult<UserSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<UserSummaryDto>>> GetUsers([FromQuery] UserFilterQuery query, CancellationToken ct)
    {
        var result = await users.GetUsersAsync(query, ct);
        return Ok(result);
    }

    [HttpGet("{id}")]
    [Authorize(Policy = "CanViewUsers")]
    [ProducesResponseType(typeof(UserDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserDetailDto>> GetUserById(string id, CancellationToken ct)
    {
        var user = await users.GetUserByIdAsync(id, ct);
        return Ok(user);
    }

    [HttpPut("{id}")]
    [Authorize(Policy = "CanManageUsers")]
    [ProducesResponseType(typeof(UserDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<UserDetailDto>> UpdateUser(string id, [FromBody] UpdateUserRequest request, CancellationToken ct)
    {
        var updated = await users.UpdateUserAsync(id, request, ct);
        return Ok(updated);
    }

    [HttpPatch("{id}/active")]
    [Authorize(Policy = "CanManageUsers")]
    [ProducesResponseType(typeof(UserSummaryDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<UserSummaryDto>> SetActiveStatus(string id, [FromBody] SetUserActiveRequest request, CancellationToken ct)
    {
        var actorId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var updated = await users.SetUserActiveAsync(actorId, id, request, ct);
        return Ok(updated);
    }

    [HttpPut("{id}/skills")]
    [Authorize(Policy = "CanManageUsers")]
    [ProducesResponseType(typeof(UserDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<UserDetailDto>> UpdateAgentSkills(string id, [FromBody] UpdateAgentSkillsRequest request, CancellationToken ct)
    {
        var updated = await users.UpdateAgentSkillsAsync(id, request, ct);
        return Ok(updated);
    }

    [HttpPatch("{id}/availability")]
    [Authorize(Policy = "CanManageUsers")]
    [ProducesResponseType(typeof(UserSummaryDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<UserSummaryDto>> UpdateAgentAvailability(string id, [FromBody] UpdateAvailabilityRequest request, CancellationToken ct)
    {
        var updated = await users.UpdateAvailabilityAsync(id, request, ct);
        return Ok(updated);
    }

    [HttpPatch("me/availability")]
    [Authorize(Roles = Roles.SupportAgent)]
    [ProducesResponseType(typeof(UserSummaryDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<UserSummaryDto>> UpdateMyAvailability([FromBody] UpdateAvailabilityRequest request, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var updated = await users.UpdateAvailabilityAsync(userId, request, ct);
        return Ok(updated);
    }
}
