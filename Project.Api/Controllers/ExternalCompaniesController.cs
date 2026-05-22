using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Project.Application.Common;
using Project.Application.DTOs;
using Project.Application.Interfaces;

namespace Project.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/external-companies")]
[Produces("application/json")]
public sealed class ExternalCompaniesController : ControllerBase
{
    private readonly IExternalCompanyService _companyService;

    public ExternalCompaniesController(IExternalCompanyService companyService)
    {
        _companyService = companyService;
    }

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<ExternalCompanyDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll([FromQuery] bool activeOnly = false) =>
        Ok(await _companyService.GetAllAsync(activeOnly));

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<ExternalCompanyDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] CreateExternalCompanyRequest request)
    {
        var result = await _companyService.CreateAsync(request, CurrentUserId);
        return result.Success ? StatusCode(StatusCodes.Status201Created, result) : BadRequest(result);
    }

    [HttpPatch("{id:long}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<ExternalCompanyDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateExternalCompanyRequest request)
    {
        var result = await _companyService.UpdateAsync(id, request, CurrentUserId);
        if (result.Success) return Ok(result);
        return result.Message.Contains("not found", StringComparison.OrdinalIgnoreCase) ? NotFound(result) : BadRequest(result);
    }
}
