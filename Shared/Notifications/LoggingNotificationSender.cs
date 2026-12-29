namespace FaydHealth.Api.Shared.Notifications;

public sealed class LoggingNotificationSender(ILogger<LoggingNotificationSender> logger) : INotificationSender
{
    public Task SendOtpAsync(string phoneNumber, string code, string purpose, CancellationToken cancellationToken = default)
    {
        // Development transport only. Production must use an approved SMS provider and never log codes.
        logger.LogInformation("SMS {Purpose} code to {PhoneNumber}: {Code}", purpose, Mask(phoneNumber), code);
        return Task.CompletedTask;
    }

    public Task SendStaffInviteAsync(
        string phoneNumber,
        string inviteCode,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken = default)
    {
        // Development transport only. Production must use an approved SMS provider and never log codes.
        logger.LogInformation(
            "SMS StaffInvite code to {PhoneNumber}: {Code} (expires {ExpiresAt})",
            Mask(phoneNumber),
            inviteCode,
            expiresAt);
        return Task.CompletedTask;
    }

    public Task SendConsentReceiptAsync(
        Guid patientId,
        Guid facilityId,
        string purpose,
        DateTimeOffset expiresAt,
        bool revoked,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformation(
            "Consent receipt patient={PatientId} facility={FacilityId} purpose={Purpose} expires={ExpiresAt} revoked={Revoked}",
            patientId,
            facilityId,
            purpose,
            expiresAt,
            revoked);
        return Task.CompletedTask;
    }

    public Task SendEmergencyAccessNoticeAsync(
        Guid patientId,
        Guid facilityId,
        string reason,
        CancellationToken cancellationToken = default)
    {
        logger.LogWarning(
            "Emergency access notice patient={PatientId} facility={FacilityId} reason={Reason}",
            patientId,
            facilityId,
            reason);
        return Task.CompletedTask;
    }

    private static string Mask(string value) =>
        value.Length <= 4 ? "****" : $"****{value[^4..]}";
}
