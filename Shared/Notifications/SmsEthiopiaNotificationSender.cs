using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using FaydHealth.Api.Modules.IdentityConsent.Services;
using Microsoft.Extensions.Options;

namespace FaydHealth.Api.Shared.Notifications;

public sealed class SmsDeliveryException() : HttpRequestException("The code could not be sent.");

/// <summary>Texts one-time codes through SMSEthiopia. Notices without a code are only logged.</summary>
public sealed class SmsEthiopiaNotificationSender(
    HttpClient http,
    IOptions<SmsEthiopiaOptions> options,
    ILogger<SmsEthiopiaNotificationSender> logger,
    ILogger<LoggingNotificationSender> noticeLogger) : INotificationSender
{
    private readonly SmsEthiopiaOptions _options = options.Value;
    private readonly LoggingNotificationSender _notices = new(noticeLogger);

    public Task SendOtpAsync(string phoneNumber, string code, string purpose, CancellationToken cancellationToken = default) =>
        SendAsync(phoneNumber, $"Your Fyda Health code is {code}", cancellationToken);

    public Task SendStaffInviteAsync(
        string phoneNumber,
        string inviteCode,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken = default) =>
        SendAsync(phoneNumber, $"Your Fyda Health invitation code is {inviteCode}", cancellationToken);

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

    /// <summary>Turns 09.., 07.. or +251.. into the 251XXXXXXXXX form.</summary>
    public static string ToMsisdn(string phoneNumber)
    {
        var digits = new string(phoneNumber.Where(char.IsAsciiDigit).ToArray());
        if (digits.StartsWith('0'))
        {
            return "251" + digits[1..];
        }

        return digits.Length == 9 ? "251" + digits : digits;
    }

    private async Task SendAsync(string phoneNumber, string text, CancellationToken cancellationToken)
    {
        var redirect = !string.IsNullOrWhiteSpace(_options.PlaceholderTo) &&
            DevelopmentDataSeeder.PlaceholderPhones.Any(seed => ToMsisdn(seed) == ToMsisdn(phoneNumber));
        var to = redirect ? _options.PlaceholderTo : phoneNumber;
        using var request = new HttpRequestMessage(HttpMethod.Post, _options.Endpoint)
        {
            Content = JsonContent.Create(new { msisdn = ToMsisdn(to), text }),
        };
        request.Headers.Add("KEY", _options.ApiKey);

        using var response = await http.SendAsync(request, cancellationToken);
        var accepted = response.IsSuccessStatusCode &&
            (await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken))
                .TryGetProperty("sent", out var sent) && sent.ValueKind == JsonValueKind.True;
        if (!accepted)
        {
            // Never log the message: it contains the code.
            // The provider's reason, with long numbers masked in case it echoes the code or phone.
            var reason = Regex.Replace(await response.Content.ReadAsStringAsync(cancellationToken), @"\d{4,}", "****");
            logger.LogError(
                "SMSEthiopia rejected a message with status {Status}: {Reason}",
                (int)response.StatusCode,
                reason[..Math.Min(reason.Length, 300)]);
            throw new SmsDeliveryException();
        }
    }
}
