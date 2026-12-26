using FydaHealth.Api.Modules.Notifications.DTOs;
using FydaHealth.Api.Modules.Notifications.Models;
using FydaHealth.Api.Modules.PatientPortal.Services;
using Microsoft.EntityFrameworkCore;

namespace FydaHealth.Api.Modules.Notifications.Services;

public sealed class NotificationService(
    IDbContextFactory<PortalDbContext> portalDbFactory,
    TimeProvider timeProvider) : INotificationService
{
    public async Task<NotificationDto> IngestAsync(IngestNotificationRequest request, CancellationToken cancellationToken = default)
    {
        var notification = new PortalNotification
        {
            RecipientId = request.RecipientId,
            Channel = string.IsNullOrWhiteSpace(request.Channel) ? "InApp" : request.Channel.Trim(),
            Title = request.Title?.Trim() ?? string.Empty,
            Body = request.Body?.Trim() ?? string.Empty,
            SourceModule = request.SourceModule?.Trim() ?? string.Empty,
            CreatedAtUtc = timeProvider.GetUtcNow()
        };

        await using var db = await portalDbFactory.CreateDbContextAsync(cancellationToken);
        db.Notifications.Add(notification);
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(notification);
    }

    public async Task<IReadOnlyList<NotificationDto>> ListForUserAsync(Guid recipientId, CancellationToken cancellationToken = default)
    {
        await using var db = await portalDbFactory.CreateDbContextAsync(cancellationToken);
        var list = await db.Notifications
            .AsNoTracking()
            .Where(notification => notification.RecipientId == recipientId)
            .OrderByDescending(notification => notification.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        return list.Select(ToDto).ToList();
    }

    public async Task<NotificationDto?> MarkReadAsync(Guid notificationId, Guid recipientId, CancellationToken cancellationToken = default)
    {
        await using var db = await portalDbFactory.CreateDbContextAsync(cancellationToken);
        var notification = await db.Notifications
            .FirstOrDefaultAsync(item => item.NotificationId == notificationId && item.RecipientId == recipientId, cancellationToken);
        if (notification is null) return null;

        notification.ReadAtUtc ??= timeProvider.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(notification);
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
