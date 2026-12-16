using FydaHealth.Api.Modules.Notifications.DTOs;

namespace FydaHealth.Api.Modules.Notifications.Services;

public interface INotificationService
{
    Task<NotificationDto> IngestAsync(IngestNotificationRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<NotificationDto>> ListForUserAsync(Guid recipientId, CancellationToken cancellationToken = default);
    Task<NotificationDto?> MarkReadAsync(Guid notificationId, Guid recipientId, CancellationToken cancellationToken = default);
}