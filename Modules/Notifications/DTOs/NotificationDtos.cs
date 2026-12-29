namespace FydaHealth.Api.Modules.Notifications.DTOs;

// Ingest contract — matches Dev 4's NotificationApiClient payload
public sealed class IngestNotificationRequest
{
    public Guid RecipientId { get; set; }
    public string Channel { get; set; } = "InApp";
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string? SourceModule { get; set; }
}

public sealed class NotificationDto
{
    public Guid NotificationId { get; init; }
    public string Channel { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Body { get; init; } = string.Empty;
    public string SourceModule { get; init; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; init; }
    public DateTimeOffset? ReadAtUtc { get; init; }
    public bool IsRead => ReadAtUtc is not null;
}