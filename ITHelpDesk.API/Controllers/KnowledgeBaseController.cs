using System.Security.Claims;
using ITHelpDesk.Application.DTOs.Features;
using ITHelpDesk.Application.Interfaces;
using ITHelpDesk.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ITHelpDesk.API.Controllers;

[ApiController]
[Route("api/kb")]
[Authorize]
[EnableRateLimiting("api")]
public sealed class KnowledgeBaseController : ControllerBase
{
    private readonly IKnowledgeBaseService kb;

    public KnowledgeBaseController(IKnowledgeBaseService kbService)
    {
        kb = kbService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<KnowledgeArticleDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<KnowledgeArticleDto>>> Search(
        [FromQuery] string? search,
        [FromQuery] int? categoryId,
        [FromQuery] bool includeDrafts = false,
        CancellationToken ct = default)
    {
        var isManagerOrAdmin = User.IsInRole(Roles.SuperAdmin) || User.IsInRole(Roles.ITAdmin) || User.IsInRole(Roles.SupportManager);
        var publishedOnly = !(includeDrafts && isManagerOrAdmin);
        return Ok(await kb.SearchAsync(search, categoryId, publishedOnly, ct));
    }

    [HttpGet("suggest")]
    [ProducesResponseType(typeof(IReadOnlyList<KnowledgeArticleDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<KnowledgeArticleDto>>> Suggest([FromQuery] string text, CancellationToken ct)
    {
        return Ok(await kb.SuggestForTextAsync(text, ct));
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(KnowledgeArticleDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<KnowledgeArticleDto>> GetById(int id, CancellationToken ct)
    {
        return Ok(await kb.GetByIdAsync(id, ct));
    }

    [HttpPost]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.ITAdmin},{Roles.SupportManager}")]
    [ProducesResponseType(typeof(KnowledgeArticleDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<KnowledgeArticleDto>> Create([FromBody] SaveKnowledgeArticleRequest request, CancellationToken ct)
    {
        var authorId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var created = await kb.CreateAsync(authorId, request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.ITAdmin},{Roles.SupportManager}")]
    [ProducesResponseType(typeof(KnowledgeArticleDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<KnowledgeArticleDto>> Update(int id, [FromBody] SaveKnowledgeArticleRequest request, CancellationToken ct)
    {
        return Ok(await kb.UpdateAsync(id, request, ct));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.ITAdmin},{Roles.SupportManager}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await kb.DeleteAsync(id, ct);
        return NoContent();
    }

    [HttpPost("{id:int}/feedback")]
    [ProducesResponseType(typeof(KnowledgeArticleDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<KnowledgeArticleDto>> SubmitFeedback(int id, [FromBody] ArticleFeedbackRequest request, CancellationToken ct)
    {
        return Ok(await kb.SubmitFeedbackAsync(id, request.IsHelpful, ct));
    }
}
