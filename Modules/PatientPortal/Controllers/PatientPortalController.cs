using FydaHealth.Api.Modules.PatientPortal.DTOs;
using FydaHealth.Api.Modules.PatientPortal.Services;
using FaydHealth.Api.Shared.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FydaHealth.Api.Modules.PatientPortal.Controllers;

[ApiController]
[Route("api/v1/portal")]
[Authorize(Policy = AuthorizationPolicies.Patient)]
public sealed class PatientPortalController(IPatientPortalService portal) : ControllerBase
{
    /// <summary>Get the logged-in patient's profile.</summary>
    [HttpGet("profile")]
    public async Task<ActionResult<PortalProfileDto>> GetProfile(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Forbid();

        var profile = await portal.GetProfileAsync(userId.Value, cancellationToken);
        return profile is null ? NotFound(new { message = "Patient not found." }) : Ok(profile);
    }

    /// <summary>Request an OTP to change the patient's phone number.</summary>
    [HttpPost("contact/verify")]
    public async Task<ActionResult<RequestContactVerifyResponse>> RequestPhoneChange(
        [FromBody] RequestContactVerifyRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Forbid();

        var result = await portal.RequestPhoneChangeAsync(userId.Value, request, cancellationToken);
        return result is null ? BadRequest(new { message = "Invalid phone number." }) : Ok(result);
    }

    /// <summary>Confirm the OTP and update the patient's phone number.</summary>
    [HttpPut("contact")]
    public async Task<ActionResult<PortalProfileDto>> ConfirmPhoneChange(
        [FromBody] ConfirmContactVerifyRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Forbid();

        var (profile, error) = await portal.ConfirmPhoneChangeAsync(userId.Value, request, cancellationToken);
        return error switch
        {
            "INVALID_CODE" => BadRequest(new { message = "The verification code is invalid or expired." }),
            "NOT_FOUND" => NotFound(new { message = "Patient not found." }),
            _ => Ok(profile)
        };
    }

    /// <summary>Get the patient's portal preferences.</summary>
    [HttpGet("preferences")]
    public async Task<ActionResult<PortalPreferencesDto>> GetPreferences(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Forbid();

        return Ok(await portal.GetPreferencesAsync(userId.Value, cancellationToken));
    }

    /// <summary>Update the patient's portal preferences.</summary>
    [HttpPut("preferences")]
    public async Task<ActionResult<PortalPreferencesDto>> UpdatePreferences(
        [FromBody] UpdatePreferencesRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Forbid();

        if (request.Language is not null && string.IsNullOrWhiteSpace(request.Language))
            return BadRequest(new { message = "Language cannot be blank." });
        if (request.Timezone is not null && string.IsNullOrWhiteSpace(request.Timezone))
            return BadRequest(new { message = "Timezone cannot be blank." });

        return Ok(await portal.UpdatePreferencesAsync(userId.Value, request, cancellationToken));
    }

    /// <summary>Register a device for push notifications.</summary>
    [HttpPost("devices")]
    public async Task<ActionResult<DeviceDto>> RegisterDevice(
        [FromBody] RegisterDeviceRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Forbid();

        if (string.IsNullOrWhiteSpace(request.DeviceToken))
            return BadRequest(new { message = "DeviceToken is required." });

        var device = await portal.RegisterDeviceAsync(userId.Value, request, cancellationToken);
        return StatusCode(201, device);
    }

    /// <summary>List the patient's registered devices.</summary>
    [HttpGet("devices")]
    public async Task<ActionResult<IReadOnlyList<DeviceDto>>> ListDevices(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Forbid();

        return Ok(await portal.ListDevicesAsync(userId.Value, cancellationToken));
    }

    /// <summary>Remove a registered device.</summary>
    [HttpDelete("devices/{deviceId:guid}")]
    public async Task<IActionResult> RemoveDevice(Guid deviceId, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Forbid();

        return await portal.RemoveDeviceAsync(userId.Value, deviceId, cancellationToken) ? NoContent() : NotFound();
    }

        /// <summary>Consolidated visit timeline across facilities.</summary>
    [HttpGet("timeline")]
    public async Task<ActionResult<IReadOnlyList<PortalTimelineItemDto>>> Timeline(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Forbid();

        return Ok(await portal.GetTimelineAsync(userId.Value, cancellationToken));
    }

    /// <summary>Read-only detail of one of the patient's own visits.</summary>
    [HttpGet("visits/{visitId:guid}")]
    public async Task<ActionResult<PortalVisitDetailDto>> VisitDetail(Guid visitId, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Forbid();

        var detail = await portal.GetVisitDetailAsync(userId.Value, visitId, cancellationToken);
        return detail is null ? NotFound(new { message = "Visit not found." }) : Ok(detail);
    }

    /// <summary>Audit events where this patient's data was accessed.</summary>
    [HttpGet("access-log")]
    public async Task<ActionResult<IReadOnlyList<PortalAccessLogDto>>> AccessLog(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Forbid();

        return Ok(await portal.GetAccessLogAsync(userId.Value, cancellationToken));
    }
        /// <summary>Patient's own prescriptions (across facilities).</summary>
    [HttpGet("prescriptions")]
    public async Task<ActionResult<IReadOnlyList<PortalPrescriptionDto>>> Prescriptions(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Forbid();

        return Ok(await portal.GetPrescriptionsAsync(userId.Value, cancellationToken));
    }

    /// <summary>Patient's active medication schedules.</summary>
    [HttpGet("schedule")]
    public async Task<ActionResult<IReadOnlyList<PortalScheduleDto>>> Schedule(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Forbid();

        return Ok(await portal.GetScheduleAsync(userId.Value, cancellationToken));
    }

    /// <summary>Personal health summary as text/plain (stub for the PDF export).</summary>
    [HttpGet("summary.pdf")]
    [Produces("text/plain")]
    public async Task<IActionResult> SummaryPdf(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId is null) return Forbid();

        var summary = await portal.GetSummaryAsync(userId.Value, cancellationToken);
        if (summary is null) return NotFound();

        // Stub: returns the summary as text/plain. A real PDF generator can replace this later.
        return Content(summary.Content, "text/plain");
    }
}