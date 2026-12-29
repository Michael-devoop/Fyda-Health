namespace FydaHealth.Api.Modules.ClinicalRecords.Models;

public enum NotificationType
{
    DoctorQueue,
    LabResultReady,
    VisitRouted
}

/// <summary>
/// Dev 5 owns the notification API; the clinical module records that a notification
/// event was raised (FR-418, FR-508 pattern) in clinical.clinical_notifications.
/// </summary>
public sealed record ClinicalNotification
{
    public Guid NotificationId { get; init; } = Guid.NewGuid();
    public NotificationType Type { get; init; }
    public string RecipientId { get; init; } = string.Empty;
    public Guid? PatientId { get; init; }
    public Guid? VisitId { get; init; }
    public string Message { get; init; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
}
