using FaydaHealth.Prescriptions.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FaydaHealth.Prescriptions.Services;

/// <summary>
/// Notifications — Dev 5's API (FR-904/FR-709). POST /api/v1/notifications with a
/// recipient, channel ("InApp" | "Email"), title and body. Delivery is BEST-EFFORT:
/// a failed notification is logged and dropped — clinical operations and dispensing are
/// never blocked by notification downtime.
/// </summary>
public interface INotificationApiClient
{
    Task PushAsync(Guid recipientId, string channel, string title, string body);
}

public class NotificationApiClient : PrescriptionApiClientBase, INotificationApiClient
{
    private readonly ILogger<NotificationApiClient> _logger;

    public NotificationApiClient(
        IHttpClientFactory httpClientFactory,
        IHttpContextAccessor httpContextAccessor,
        IOptions<PrescriptionServiceClientsOptions> options,
        ILogger<NotificationApiClient> logger)
        : base(httpClientFactory, httpContextAccessor, options)
    {
        _logger = logger;
    }

    protected override string BaseUrlConfigKey => "Notifications";

    public async Task PushAsync(Guid recipientId, string channel, string title, string body)
    {
        try
        {
            using var response = await SendAsync(HttpMethod.Post, "api/v1/notifications", new
            {
                recipientId,
                channel,
                title,
                body,
                sourceModule = "prescriptions"
            });
            if (!response.IsSuccessStatusCode)
                _logger.LogWarning("Notification API returned HTTP {Status} pushing to {RecipientId}",
                    (int)response.StatusCode, recipientId);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Notification API unreachable — notification to {RecipientId} dropped",
                recipientId);
        }
    }
}
