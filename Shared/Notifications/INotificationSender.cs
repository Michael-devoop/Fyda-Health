namespace FaydHealth.Api.Shared.Notifications;

public interface INotificationSender
{
    Task SendOtpAsync(string phoneNumber, string code, string purpose, CancellationToken cancellationToken = default);

    Task SendConsentReceiptAsync(
        Guid patientId,
        Guid facilityId,
        string purpose,
        DateTimeOffset expiresAt,
        bool revoked,
        CancellationToken cancellationToken = default);

    Task SendEmergencyAccessNoticeAsync(
        Guid patientId,
        Guid facilityId,
        string reason,
        CancellationToken cancellationToken = default);
}
