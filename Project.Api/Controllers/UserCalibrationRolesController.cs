using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Project.Application.Common;
using Project.Application.DTOs;
using Project.Application.Interfaces;

namespace Project.Api.Controllers;

[Authorize(Roles = "Admin")]
[ApiController]
[Route("api/users/{userId:int}/calibration-roles")]
[Produces("application/json")]
public sealed class UserCalibrationRolesController : ControllerBase
{
    private readonly IUserCalibrationRoleService _roleService;

    public UserCalibrationRolesController(IUserCalibrationRoleService roleService)
    {
        _roleService = roleService;
    }

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<UserCalibrationRoleDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByUserId(int userId)
    {
        var result = await _roleService.GetByUserIdAsync(userId);
        return result.Success ? Ok(result) : NotFound(result);
    }

    [HttpPut]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<UserCalibrationRoleDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Replace(int userId, [FromBody] SetUserCalibrationRolesRequest request)
    {
        var result = await _roleService.ReplaceRolesAsync(userId, request, CurrentUserId);
        if (result.Success) return Ok(result);
        return result.Message.Contains("not found", StringComparison.OrdinalIgnoreCase) ? NotFound(result) : BadRequest(result);
    }
}
