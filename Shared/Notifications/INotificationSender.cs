namespace FaydHealth.Api.Shared.Notifications;

public interface INotificationSender
{
    Task SendOtpAsync(string phoneNumber, string code, string purpose, CancellationToken cancellationToken = default);

    /// <summary>
    /// Delivers a one-time staff invitation code. The Development transport is a fake/logging
    /// sender; production must use an approved SMS provider and must not log the code.
    /// </summary>
    Task SendStaffInviteAsync(
        string phoneNumber,
        string inviteCode,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken = default);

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
