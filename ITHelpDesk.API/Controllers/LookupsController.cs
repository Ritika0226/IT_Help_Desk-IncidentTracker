using ITHelpDesk.Application.DTOs.Features;
using ITHelpDesk.Application.Interfaces;
using ITHelpDesk.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ITHelpDesk.API.Controllers;

[ApiController]
[Route("api/lookups")]
[EnableRateLimiting("api")]
public sealed class LookupsController : ControllerBase
{
    private readonly ILookupService lookups;

    public LookupsController(ILookupService lookupService)
    {
        lookups = lookupService;
    }

    [HttpGet("departments")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IReadOnlyList<DepartmentDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<DepartmentDto>>> GetDepartments([FromQuery] bool activeOnly = true, CancellationToken ct = default)
        => Ok(await lookups.GetDepartmentsAsync(activeOnly, ct));

    [HttpPost("departments")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.ITAdmin}")]
    public async Task<ActionResult<DepartmentDto>> CreateDepartment([FromBody] SaveDepartmentRequest request, CancellationToken ct)
        => Ok(await lookups.SaveDepartmentAsync(null, request, ct));

    [HttpPut("departments/{id:int}")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.ITAdmin}")]
    public async Task<ActionResult<DepartmentDto>> UpdateDepartment(int id, [FromBody] SaveDepartmentRequest request, CancellationToken ct)
        => Ok(await lookups.SaveDepartmentAsync(id, request, ct));

    [HttpGet("categories")]
    [Authorize]
    [ProducesResponseType(typeof(IReadOnlyList<CategoryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CategoryDto>>> GetCategories([FromQuery] bool activeOnly = true, CancellationToken ct = default)
        => Ok(await lookups.GetCategoriesAsync(activeOnly, ct));

    [HttpPost("categories")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.ITAdmin}")]
    public async Task<ActionResult<CategoryDto>> CreateCategory([FromBody] SaveCategoryRequest request, CancellationToken ct)
        => Ok(await lookups.SaveCategoryAsync(null, request, ct));

    [HttpPut("categories/{id:int}")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.ITAdmin}")]
    public async Task<ActionResult<CategoryDto>> UpdateCategory(int id, [FromBody] SaveCategoryRequest request, CancellationToken ct)
        => Ok(await lookups.SaveCategoryAsync(id, request, ct));

    [HttpPost("subcategories")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.ITAdmin}")]
    public async Task<ActionResult<SubCategoryDto>> CreateSubCategory([FromBody] SaveSubCategoryRequest request, CancellationToken ct)
        => Ok(await lookups.SaveSubCategoryAsync(null, request, ct));

    [HttpPut("subcategories/{id:int}")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.ITAdmin}")]
    public async Task<ActionResult<SubCategoryDto>> UpdateSubCategory(int id, [FromBody] SaveSubCategoryRequest request, CancellationToken ct)
        => Ok(await lookups.SaveSubCategoryAsync(id, request, ct));

    [HttpGet("sla-policies")]
    [Authorize]
    public async Task<ActionResult<IReadOnlyList<SlaPolicyDto>>> GetSlaPolicies(CancellationToken ct)
        => Ok(await lookups.GetSlaPoliciesAsync(ct));

    [HttpPut("sla-policies/{id:int}")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.ITAdmin},{Roles.SupportManager}")]
    public async Task<ActionResult<SlaPolicyDto>> UpdateSlaPolicy(int id, [FromBody] UpdateSlaPolicyRequest request, CancellationToken ct)
        => Ok(await lookups.UpdateSlaPolicyAsync(id, request, ct));

    [HttpGet("holidays")]
    [Authorize]
    public async Task<ActionResult<IReadOnlyList<HolidayDto>>> GetHolidays(CancellationToken ct)
        => Ok(await lookups.GetHolidaysAsync(ct));

    [HttpPost("holidays")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.ITAdmin},{Roles.SupportManager}")]
    public async Task<ActionResult<HolidayDto>> CreateHoliday([FromBody] CreateHolidayRequest request, CancellationToken ct)
        => Ok(await lookups.CreateHolidayAsync(request, ct));

    [HttpDelete("holidays/{id:int}")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.ITAdmin},{Roles.SupportManager}")]
    public async Task<IActionResult> DeleteHoliday(int id, CancellationToken ct)
    {
        await lookups.DeleteHolidayAsync(id, ct);
        return NoContent();
    }
}
