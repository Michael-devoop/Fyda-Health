using System.Collections.Concurrent;
using FydaHealth.Api.Modules.Notifications.DTOs;
using FydaHealth.Api.Modules.Notifications.Models;

namespace FydaHealth.Api.Modules.Notifications.Services;

public sealed class NotificationService : INotificationService
{
    private readonly ConcurrentQueue<PortalNotification> _store = new();

    public Task<NotificationDto> IngestAsync(IngestNotificationRequest request, CancellationToken cancellationToken = default)
    {
        var notification = new PortalNotification
        {
            RecipientId = request.RecipientId,
            Channel = string.IsNullOrWhiteSpace(request.Channel) ? "InApp" : request.Channel.Trim(),
            Title = request.Title?.Trim() ?? string.Empty,
            Body = request.Body?.Trim() ?? string.Empty,
            SourceModule = request.SourceModule?.Trim() ?? string.Empty
        };

        _store.Enqueue(notification);
        return Task.FromResult(ToDto(notification));
    }

    public Task<IReadOnlyList<NotificationDto>> ListForUserAsync(Guid recipientId, CancellationToken cancellationToken = default)
    {
        var list = _store
            .Where(n => n.RecipientId == recipientId)
            .OrderByDescending(n => n.CreatedAtUtc)
            .Select(ToDto)
            .ToList();

        return Task.FromResult<IReadOnlyList<NotificationDto>>(list);
    }

    public Task<NotificationDto?> MarkReadAsync(Guid notificationId, Guid recipientId, CancellationToken cancellationToken = default)
    {
        var notification = _store.FirstOrDefault(n => n.NotificationId == notificationId && n.RecipientId == recipientId);
        if (notification is null) return Task.FromResult<NotificationDto?>(null);

        notification.ReadAtUtc ??= DateTimeOffset.UtcNow;
        return Task.FromResult<NotificationDto?>(ToDto(notification));
    }

    private static NotificationDto ToDto(PortalNotification n) => new()
    {
        NotificationId = n.NotificationId,
        Channel = n.Channel,
        Title = n.Title,
        Body = n.Body,
        SourceModule = n.SourceModule,
        CreatedAtUtc = n.CreatedAtUtc,
        ReadAtUtc = n.ReadAtUtc
    };
}