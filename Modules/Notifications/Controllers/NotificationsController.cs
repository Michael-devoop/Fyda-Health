using FydaHealth.Api.Modules.Notifications.DTOs;
using FydaHealth.Api.Modules.Notifications.Services;
using FaydHealth.Api.Shared.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FydaHealth.Api.Modules.Notifications.Controllers;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.Patient)]
[Route("api/v1")]
public sealed class NotificationsController(INotificationService notifications) : ControllerBase
{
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