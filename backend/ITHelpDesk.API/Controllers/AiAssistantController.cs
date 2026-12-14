using ITHelpDesk.Application.DTOs.Features;
using ITHelpDesk.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ITHelpDesk.API.Controllers;

[ApiController]
[Route("api/ai-assistant")]
[Authorize]
[EnableRateLimiting("api")]
public sealed class AiAssistantController : ControllerBase
{
    private readonly IAiAssistantService assistant;

    public AiAssistantController(IAiAssistantService aiAssistantService)
    {
        assistant = aiAssistantService;
    }

    [HttpPost("chat")]
    [ProducesResponseType(typeof(AiChatResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<AiChatResponse>> Chat(
        [FromBody] AiChatRequest request,
        CancellationToken ct)
    {
        return Ok(await assistant.ChatAsync(request, ct));
    }

    [HttpPost("prepare-ticket")]
    [ProducesResponseType(typeof(AiTicketDraftDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<AiTicketDraftDto>> PrepareTicket(
        [FromBody] AiPrepareTicketRequest request,
        CancellationToken ct)
    {
        return Ok(await assistant.PrepareTicketAsync(request, ct));
    }

    [HttpPost("feedback")]
    [ProducesResponseType(typeof(AiChatResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<AiChatResponse>> Feedback(
        [FromBody] AiFeedbackRequest request,
        CancellationToken ct)
    {
        return Ok(await assistant.FeedbackAsync(request, ct));
    }
}
