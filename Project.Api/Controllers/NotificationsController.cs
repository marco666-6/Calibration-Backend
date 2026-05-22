using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Project.Application.Common;
using Project.Application.DTOs;
using Project.Application.Interfaces;
using System.Security.Claims;

namespace Project.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public sealed class NotificationsController : ControllerBase
{
    private readonly INotificationService _notificationService;

    public NotificationsController(INotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<NotificationDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetInbox([FromQuery] NotificationFilterParams filters)
    {
        var result = await _notificationService.GetInboxAsync(CurrentUserId, filters);
        return Ok(result);
    }

    [HttpGet("unread-count")]
    [ProducesResponseType(typeof(ApiResponse<NotificationUnreadCountDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUnreadCount()
    {
        var result = await _notificationService.GetUnreadCountAsync(CurrentUserId);
        return Ok(result);
    }

    [HttpGet("preferences")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<NotificationPreferenceDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPreferences()
    {
        var result = await _notificationService.GetPreferencesAsync(CurrentUserId);
        return Ok(result);
    }

    [HttpPut("preferences/{type}")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<NotificationPreferenceDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpsertPreference(string type, [FromBody] UpdateNotificationPreferenceRequest request)
    {
        var result = await _notificationService.UpsertPreferenceAsync(CurrentUserId, type, request);
        if (!result.Success) return BadRequest(result);
        return Ok(result);
    }

    [HttpPost("{notificationId:long}/read")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> MarkAsRead(long notificationId)
    {
        var result = await _notificationService.MarkAsReadAsync(CurrentUserId, notificationId);
        return result.Success ? Ok(result) : NotFound(result);
    }

    [HttpPost("read-all")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> MarkAllAsRead()
    {
        var result = await _notificationService.MarkAllAsReadAsync(CurrentUserId);
        return Ok(result);
    }
}
