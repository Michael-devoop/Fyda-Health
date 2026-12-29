namespace FydaHealth.Api.Modules.Notifications.Models;

public sealed class PortalNotification
{
    public Guid NotificationId { get; init; } = Guid.NewGuid();
    public Guid RecipientId { get; init; }
    public string Channel { get; init; } = "InApp";     // InApp | Email | Sms
    public string Title { get; init; } = string.Empty;
    public string Body { get; init; } = string.Empty;
    public string SourceModule { get; init; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ReadAtUtc { get; set; }
}