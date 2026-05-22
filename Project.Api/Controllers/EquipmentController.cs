using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Project.Application.Common;
using Project.Application.DTOs;
using Project.Application.Interfaces;

namespace Project.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/equipment")]
[Produces("application/json")]
public sealed class EquipmentController : ControllerBase
{
    private readonly IEquipmentService _equipmentService;

    public EquipmentController(IEquipmentService equipmentService)
    {
        _equipmentService = equipmentService;
    }

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<EquipmentDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPaged([FromQuery] EquipmentFilterParams filters) =>
        Ok(await _equipmentService.GetPagedAsync(filters));

    [HttpGet("due")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<DueEquipmentDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDue([FromQuery] string calibrationType, [FromQuery] int targetMonth, [FromQuery] int targetYear)
    {
        var result = await _equipmentService.GetDueAsync(calibrationType, targetMonth, targetYear);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<EquipmentDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetById(long id)
    {
        var result = await _equipmentService.GetByIdAsync(id);
        return result.Success ? Ok(result) : NotFound(result);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<EquipmentDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] CreateEquipmentRequest request)
    {
        var result = await _equipmentService.CreateAsync(request, CurrentUserId);
        return result.Success
            ? CreatedAtAction(nameof(GetById), new { id = result.Data!.Id }, result)
            : BadRequest(result);
    }

    [HttpPatch("{id:long}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<EquipmentDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateEquipmentRequest request)
    {
        var result = await _equipmentService.UpdateAsync(id, request, CurrentUserId);
        if (result.Success) return Ok(result);
        return result.Message.Contains("not found", StringComparison.OrdinalIgnoreCase) ? NotFound(result) : BadRequest(result);
    }

    [HttpDelete("{id:long}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Delete(long id)
    {
        var result = await _equipmentService.DeleteAsync(id);
        return result.Success ? Ok(result) : NotFound(result);
    }
}
