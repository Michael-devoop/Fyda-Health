using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.Options;

namespace FaydHealth.Api.Shared.Notifications;

/// <summary>Emails one-time codes through Resend. Notices without a code are only logged.</summary>
public sealed class ResendNotificationSender(
    HttpClient http,
    IOptions<ResendOptions> options,
    ILogger<ResendNotificationSender> logger,
    ILogger<LoggingNotificationSender> noticeLogger) : INotificationSender
{
    private readonly ResendOptions _options = options.Value;
    private readonly LoggingNotificationSender _notices = new(noticeLogger);

    public Task SendOtpAsync(string phoneNumber, string code, string purpose, CancellationToken cancellationToken = default) =>
        SendAsync(
            $"Fyda Health {purpose} code",
            $"Code for the account with phone {Mask(phoneNumber)}: {code}",
            cancellationToken);

    public Task SendStaffInviteAsync(
        string phoneNumber,
        string inviteCode,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken = default) =>
        SendAsync(
            "Fyda Health staff invitation",
            $"Invitation code for phone {Mask(phoneNumber)}: {inviteCode}\nExpires {expiresAt:u}.",
            cancellationToken);

    public Task SendConsentReceiptAsync(
        Guid patientId,
        Guid facilityId,
        string purpose,
        DateTimeOffset expiresAt,
        bool revoked,
        CancellationToken cancellationToken = default) =>
        _notices.SendConsentReceiptAsync(patientId, facilityId, purpose, expiresAt, revoked, cancellationToken);

    public Task SendEmergencyAccessNoticeAsync(
        Guid patientId,
        Guid facilityId,
        string reason,
        CancellationToken cancellationToken = default) =>
        _notices.SendEmergencyAccessNoticeAsync(patientId, facilityId, reason, cancellationToken);

    private async Task SendAsync(string subject, string text, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.resend.com/emails")
        {
            Content = JsonContent.Create(new { from = _options.From, to = new[] { _options.To }, subject, text }),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);

        using var response = await http.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            // Never log the message: it contains the code.
            logger.LogError("Resend rejected an email with status {Status}.", (int)response.StatusCode);
            throw new HttpRequestException("The code could not be emailed.");
        }
    }

    private static string Mask(string value) =>
        value.Length <= 4 ? "****" : $"****{value[^4..]}";
}
