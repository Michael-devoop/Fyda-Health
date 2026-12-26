using FydaHealth.Api.Modules.Notifications.DTOs;
using FydaHealth.Api.Modules.Notifications.Services;
using FaydHealth.Api.Shared.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FydaHealth.Api.Modules.Notifications.Controllers;

[ApiController]
[Route("api/v1")]
public sealed class NotificationsController(INotificationService notifications) : ControllerBase
{
    /// <summary>
    /// Ingest a notification from another module (Dev 4 Prescriptions/Pharmacy).
    /// Matches their NotificationApiClient contract. Internal — no auth required.
    /// </summary>
    [HttpPost("notifications")]
    [AllowAnonymous]
    public async Task<ActionResult<NotificationDto>> Ingest(
        [FromBody] IngestNotificationRequest request,
        CancellationToken cancellationToken)
    {
        if (request.RecipientId == Guid.Empty)
            return BadRequest(new { message = "RecipientId is required." });
        if (string.IsNullOrWhiteSpace(request.Title) || string.IsNullOrWhiteSpace(request.Body))
            return BadRequest(new { message = "Title and Body are required." });
        var channel = string.IsNullOrWhiteSpace(request.Channel) ? "InApp" : request.Channel.Trim();
        if (channel is not ("InApp" or "Email" or "Sms"))
            return BadRequest(new { message = "Channel must be InApp, Email, or Sms." });

        var notification = await notifications.IngestAsync(request, cancellationToken);
        return Accepted(notification);
    }

    /// <summary>Patient reads their own notifications.</summary>
    [HttpGet("portal/notifications")]
    [Authorize(Policy = AuthorizationPolicies.Patient)]
    public async Task<ActionResult<IReadOnlyList<NotificationDto>>> Mine(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Forbid();

        var list = await notifications.ListForUserAsync(userId.Value, cancellationToken);
        return Ok(list);
    }

    /// <summary>Patient marks a notification as read.</summary>
    [HttpPut("portal/notifications/{notificationId:guid}/read")]
    [Authorize(Policy = AuthorizationPolicies.Patient)]
    public async Task<ActionResult<NotificationDto>> MarkRead(Guid notificationId, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Forbid();

        var result = await notifications.MarkReadAsync(notificationId, userId.Value, cancellationToken);
        return result is null ? NotFound(new { message = "Notification not found." }) : Ok(result);
    }
}