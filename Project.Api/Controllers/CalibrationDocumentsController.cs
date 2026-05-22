using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Project.Application.Common;
using Project.Application.DTOs;
using Project.Application.Interfaces;

namespace Project.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/calibration-documents")]
[Produces("application/json")]
public sealed class CalibrationDocumentsController : ControllerBase
{
    private readonly ICalibrationDocumentService _documentService;

    public CalibrationDocumentsController(ICalibrationDocumentService documentService)
    {
        _documentService = documentService;
    }

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<CalibrationDocumentDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPaged([FromQuery] CalibrationDocumentFilterParams filters) =>
        Ok(await _documentService.GetPagedAsync(filters));

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<CalibrationDocumentDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetById(long id)
    {
        var result = await _documentService.GetByIdAsync(id);
        return result.Success ? Ok(result) : NotFound(result);
    }

    [HttpPost("internal/plans")]
    [ProducesResponseType(typeof(ApiResponse<CalibrationDocumentDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateInternalPlan([FromBody] CreateInternalCalibrationPlanRequest request)
    {
        var result = await _documentService.CreateInternalPlanAsync(request, CurrentUserId);
        return result.Success ? StatusCode(StatusCodes.Status201Created, result) : BadRequest(result);
    }

    [HttpPost("external/plans")]
    [ProducesResponseType(typeof(ApiResponse<CalibrationDocumentDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateExternalPlan([FromBody] CreateExternalCalibrationPlanRequest request)
    {
        var result = await _documentService.CreateExternalPlanAsync(request, CurrentUserId);
        return result.Success ? StatusCode(StatusCodes.Status201Created, result) : BadRequest(result);
    }

    [HttpPatch("{id:long}/equipment/{rowId:long}/include")]
    public async Task<IActionResult> ToggleEquipment(long id, long rowId, [FromBody] ToggleCalibrationEquipmentRequest request)
    {
        var result = await _documentService.ToggleEquipmentAsync(id, rowId, request, CurrentUserId);
        return ToActionResult(result);
    }

    [HttpPatch("{id:long}/equipment/{rowId:long}/overdue-handling")]
    public async Task<IActionResult> UpdateOverdueHandling(long id, long rowId, [FromBody] UpdateOverdueDateHandlingRequest request)
    {
        var result = await _documentService.UpdateOverdueHandlingAsync(id, rowId, request, CurrentUserId);
        return ToActionResult(result);
    }

    [HttpPatch("{id:long}/equipment/{rowId:long}/result")]
    public async Task<IActionResult> RecordResult(long id, long rowId, [FromBody] RecordCalibrationResultRequest request)
    {
        var result = await _documentService.RecordResultAsync(id, rowId, request, CurrentUserId);
        return ToActionResult(result);
    }

    [HttpPost("{id:long}/equipment/{rowId:long}/undo-result")]
    public async Task<IActionResult> UndoResult(long id, long rowId)
    {
        var result = await _documentService.UndoResultAsync(id, rowId, CurrentUserId);
        return ToActionResult(result);
    }

    [HttpPost("{id:long}/approve")]
    public async Task<IActionResult> Approve(long id, [FromBody] CalibrationApprovalActionRequest request)
    {
        var result = await _documentService.ApproveAsync(id, request, CurrentUserId);
        return ToActionResult(result);
    }

    [HttpPost("{id:long}/undo-approval")]
    public async Task<IActionResult> UndoApproval(long id, [FromBody] CalibrationApprovalActionRequest request)
    {
        var result = await _documentService.UndoApprovalAsync(id, request, CurrentUserId);
        return ToActionResult(result);
    }

    [HttpPost("{id:long}/restart-approval")]
    public async Task<IActionResult> RestartApproval(long id, [FromBody] CalibrationApprovalActionRequest request)
    {
        var result = await _documentService.RestartApprovalAsync(id, request, CurrentUserId);
        return ToActionResult(result);
    }

    [HttpPost("{id:long}/lock")]
    public async Task<IActionResult> Lock(long id, [FromBody] CalibrationApprovalActionRequest request)
    {
        var result = await _documentService.LockAsync(id, request, CurrentUserId);
        return ToActionResult(result);
    }

    [HttpGet("{id:long}/pdf")]
    [Produces("application/pdf")]
    public async Task<IActionResult> DownloadPdf(long id)
    {
        var result = await _documentService.GetPdfAsync(id);
        if (!result.Success)
            return result.Message.Contains("not found", StringComparison.OrdinalIgnoreCase) ? NotFound(result) : BadRequest(result);

        return File(result.Data!.Content, result.Data.ContentType, result.Data.FileName);
    }

    private IActionResult ToActionResult(ApiResponse<CalibrationDocumentDto> result)
    {
        if (result.Success) return Ok(result);
        return result.Message.Contains("not found", StringComparison.OrdinalIgnoreCase) ? NotFound(result) : BadRequest(result);
    }
}
