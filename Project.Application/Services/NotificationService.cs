using Project.Application.Common;
using Project.Application.DTOs;
using Project.Application.Interfaces;
using Project.Domain.Entities;

namespace Project.Application.Services;

public sealed class NotificationService : INotificationService
{
    private readonly INotificationRepository _notificationRepo;

    public NotificationService(INotificationRepository notificationRepo)
    {
        _notificationRepo = notificationRepo;
    }

    public async Task<ApiResponse<PagedResult<NotificationDto>>> GetInboxAsync(int currentUserId, NotificationFilterParams filters)
    {
        var (items, totalCount) = await _notificationRepo.GetInboxAsync(currentUserId, filters);
        var result = PagedResult<NotificationDto>.Create(items.Select(MapToDto), totalCount, filters);
        return ApiResponse<PagedResult<NotificationDto>>.Ok(result, "Notifications retrieved.");
    }

    public async Task<ApiResponse<NotificationUnreadCountDto>> GetUnreadCountAsync(int currentUserId)
    {
        var unreadCount = await _notificationRepo.GetUnreadCountAsync(currentUserId);
        return ApiResponse<NotificationUnreadCountDto>.Ok(new NotificationUnreadCountDto(unreadCount), "Unread count retrieved.");
    }

    public async Task<ApiResponse> MarkAsReadAsync(int currentUserId, long notificationId)
    {
        var notification = await _notificationRepo.GetByIdAsync(notificationId);
        if (notification == null || notification.UserId != currentUserId)
            return ApiResponse.Fail("Notification not found.");

        if (notification.IsRead)
            return ApiResponse.Ok("Notification already marked as read.");

        await _notificationRepo.MarkAsReadAsync(currentUserId, notificationId, DateTime.UtcNow);
        return ApiResponse.Ok("Notification marked as read.");
    }

    public async Task<ApiResponse> MarkAllAsReadAsync(int currentUserId)
    {
        await _notificationRepo.MarkAllAsReadAsync(currentUserId, DateTime.UtcNow);
        return ApiResponse.Ok("All notifications marked as read.");
    }

    public async Task<ApiResponse<IEnumerable<NotificationPreferenceDto>>> GetPreferencesAsync(int currentUserId)
    {
        var existing = (await _notificationRepo.GetPreferencesAsync(currentUserId))
            .ToDictionary(item => item.Type, item => item.Enabled, StringComparer.OrdinalIgnoreCase);

        var items = CalibrationNotificationTypes.All
            .Select(type => new NotificationPreferenceDto(type, existing.TryGetValue(type, out var enabled) ? enabled : true))
            .ToList();

        return ApiResponse<IEnumerable<NotificationPreferenceDto>>.Ok(items, "Notification preferences retrieved.");
    }

    public async Task<ApiResponse<IEnumerable<NotificationPreferenceDto>>> UpsertPreferenceAsync(int currentUserId, string type, UpdateNotificationPreferenceRequest request)
    {
        if (!CalibrationNotificationTypes.All.Contains(type))
            return ApiResponse<IEnumerable<NotificationPreferenceDto>>.Fail("Unsupported notification preference type.");

        await _notificationRepo.UpsertPreferenceAsync(new NotificationPreference
        {
            UserId = currentUserId,
            Type = type,
            Enabled = request.Enabled,
            UpdatedAt = DateTime.UtcNow
        });

        return await GetPreferencesAsync(currentUserId);
    }

    public async Task CreateAsync(CreateNotificationRequest request)
    {
        if (request.UserIds == null || request.UserIds.Count == 0)
            return;

        var recipients = request.UserIds
            .Distinct()
            .ToList();

        if (CalibrationNotificationTypes.All.Contains(request.Type))
        {
            var filteredRecipients = new List<int>();
            foreach (var userId in recipients)
            {
                var preference = (await _notificationRepo.GetPreferencesAsync(userId))
                    .FirstOrDefault(item => string.Equals(item.Type, request.Type, StringComparison.OrdinalIgnoreCase));

                if (preference == null || preference.Enabled)
                    filteredRecipients.Add(userId);
            }

            recipients = filteredRecipients;
        }

        if (recipients.Count == 0)
            return;

        var now = DateTime.UtcNow;
        var notifications = recipients
            .Select(userId => new NotificationItem
            {
                UserId = userId,
                Type = request.Type,
                Title = request.Title,
                Message = request.Message,
                LinkUrl = request.LinkUrl,
                MetadataJson = request.MetadataJson,
                IsRead = false,
                CreatedAt = now,
                ReadAt = null
            });

        await _notificationRepo.CreateManyAsync(notifications);
    }

    private static NotificationDto MapToDto(NotificationItem item) =>
        new(
            item.Id,
            item.UserId,
            item.Type,
            item.Title,
            item.Message,
            item.LinkUrl,
            item.MetadataJson,
            item.IsRead,
            item.CreatedAt,
            item.ReadAt
        );
}
