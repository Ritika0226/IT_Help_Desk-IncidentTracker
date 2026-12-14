using ITHelpDesk.Application.DTOs.Features;
using ITHelpDesk.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ITHelpDesk.API.Controllers;

[ApiController]
[Route("api/ai")]
[Authorize]
[EnableRateLimiting("api")]
public sealed class AiController : ControllerBase
{
    private readonly IAiClassifierService ai;

    public AiController(IAiClassifierService aiClassifierService)
    {
        ai = aiClassifierService;
    }

    [HttpPost("classify")]
    [ProducesResponseType(typeof(AiClassifyResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<AiClassifyResponse>> Classify([FromBody] AiClassifyRequest request, CancellationToken ct)
    {
        return Ok(await ai.ClassifyAsync(request, ct));
    }
}
